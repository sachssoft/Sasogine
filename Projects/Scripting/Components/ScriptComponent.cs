using Sachssoft.Engine.Components;
using Sachssoft.Engine.Scenes;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace Sachssoft.Engine.Scripting;

/// <summary>Manages multiple independent script attachments on an application-owned object.</summary>
/// <remarks>
/// Add at most one instance to a standard component collection. Explicitly load and unload it with the owner.
/// Instances are created on the first permitted dispatch, not when editor assets are merely loaded.
/// All lifecycle operations must take place on the owning application thread. Reentrant lifecycle and collection mutations are rejected.
/// </remarks>
public sealed class ScriptComponent : IResourceComponent, IUpdatableComponent, IDrawableComponent, IDisposable
{
    /// <summary>Restricted host associated with the owning object.</summary>
    private readonly IScriptHost _host;

    /// <summary>Stores attachments in deterministic insertion order.</summary>
    private readonly List<ScriptAttachment> _scripts = new();

    /// <summary>Exposes a non-mutable view of the attachments.</summary>
    private readonly ReadOnlyCollection<ScriptAttachment> _readOnlyScripts;

    /// <summary>Supplies interpreter creation and source resolution.</summary>
    private readonly ScriptService _service;

    /// <summary>Tracks whether the latest dispatch policy permits cleanup callbacks.</summary>
    private bool _allowCleanupCallbacks;

    /// <summary>Prevents operations from modifying the component during a callback.</summary>
    private bool _isDispatching;

    /// <summary>Tracks whether the component was permanently disposed.</summary>
    private bool _isDisposed;

    /// <summary>Tracks the component's execution enable flag.</summary>
    private bool _isEnabled = true;

    /// <summary>Creates an optional script component with no attached scripts.</summary>
    /// <param name="service">Configured scripting service.</param>
    /// <param name="host">Restricted host of the owning object.</param>
    public ScriptComponent(ScriptService service, IScriptHost host)
    {
        ArgumentNullException.ThrowIfNull(service);
        ArgumentNullException.ThrowIfNull(host);

        _service = service;
        _host = host;
        _readOnlyScripts = _scripts.AsReadOnly();
    }

    /// <summary>Gets the scripts in their configured execution order.</summary>
    public IReadOnlyList<ScriptAttachment> Scripts => _readOnlyScripts;

    /// <inheritdoc/>
    public bool IsLoaded
    {
        get;
        private set;
    }

    /// <summary>Gets or sets whether the component participates in script dispatch.</summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            ThrowIfUnavailable();

            if (_isEnabled == value)
                return;

            _isEnabled = value;

            if (!value)
                DeactivateAll(_allowCleanupCallbacks);
        }
    }

    /// <summary>Gets or sets whether scene callbacks are permitted outside normal game mode.</summary>
    /// <remarks>Defaults to false. Explicit application-driven callbacks remain the application's responsibility.</remarks>
    public bool AllowNonGameExecution
    {
        get;
        set;
    }

    /// <summary>Gets or sets whether the optional per-view script drawing callback is dispatched.</summary>
    public bool EnableDrawCallback
    {
        get;
        set;
    }

    /// <summary>Attaches a script definition without running it immediately.</summary>
    /// <param name="definition">Script definition with an identifier unique in this component.</param>
    /// <param name="isEnabled">Initial enable flag.</param>
    /// <returns>The new attachment.</returns>
    /// <exception cref="ArgumentException">The script identifier is already attached.</exception>
    public ScriptAttachment Add(ScriptDefinition definition, bool isEnabled = true)
    {
        ThrowIfUnavailable();
        ArgumentNullException.ThrowIfNull(definition);

        if (Find(definition.Id) != null)
            throw new ArgumentException($"Script '{definition.Id}' is already attached.", nameof(definition));

        var attachment = new ScriptAttachment(definition, isEnabled);
        _scripts.Add(attachment);
        return attachment;
    }

    /// <summary>Removes and releases an attached script.</summary>
    /// <param name="id">Attachment identifier.</param>
    /// <returns>True when an attachment was removed.</returns>
    public bool Remove(string id)
    {
        ThrowIfUnavailable();
        var script = Find(id);

        if (script == null)
            return false;

        _scripts.Remove(script);
        _isDispatching = true;

        try
        {
            script.Destroy(_allowCleanupCallbacks);
        }
        finally
        {
            _isDispatching = false;
        }

        return true;
    }

    /// <summary>Finds an attachment using its case-sensitive identifier.</summary>
    /// <param name="id">Attachment identifier.</param>
    /// <returns>The attachment when found; otherwise null.</returns>
    public ScriptAttachment? Find(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);

        foreach (var script in _scripts)
        {
            if (string.Equals(script.Id, id, StringComparison.Ordinal))
                return script;
        }

        return null;
    }

    /// <summary>Changes one attachment's enable flag without losing its runtime state.</summary>
    /// <param name="id">Attachment identifier.</param>
    /// <param name="isEnabled">New enable flag.</param>
    /// <returns>True when the attachment exists.</returns>
    public bool SetScriptEnabled(string id, bool isEnabled)
    {
        ThrowIfUnavailable();
        var script = Find(id);

        if (script == null)
            return false;

        if (script.IsEnabled == isEnabled)
            return true;

        script.IsEnabled = isEnabled;

        if (!isEnabled)
        {
            _isDispatching = true;

            try
            {
                script.Deactivate(_allowCleanupCallbacks);
            }
            finally
            {
                _isDispatching = false;
            }
        }

        return true;
    }

    /// <inheritdoc/>
    public void Load()
    {
        ThrowIfUnavailable();
        IsLoaded = true;
    }

    /// <inheritdoc/>
    public void Unload()
    {
        ThrowIfUnavailable();

        if (!IsLoaded)
            return;

        IsLoaded = false;

        try
        {
            DestroyAll();
        }
        finally
        {
            _allowCleanupCallbacks = false;
        }
    }

    /// <inheritdoc/>
    public void Update(SceneUpdateContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        ThrowIfUnavailable();

        if (!CanRunInMode(context.RuntimeMode))
        {
            _allowCleanupCallbacks = false;
            DeactivateAll(false);
            return;
        }

        Update(context.ElapsedTimeInSeconds);
    }

    /// <summary>Dispatches a regular update with an explicit elapsed time.</summary>
    /// <param name="elapsedSeconds">Non-negative elapsed time in seconds.</param>
    public void Update(float elapsedSeconds) => DispatchTimed(ScriptLifecycle.Update, elapsedSeconds);

    /// <summary>Dispatches a fixed update; the application owns the fixed-step simulation.</summary>
    /// <param name="elapsedSeconds">Non-negative fixed-step duration in seconds.</param>
    public void FixedUpdate(float elapsedSeconds) => DispatchTimed(ScriptLifecycle.FixedUpdate, elapsedSeconds);

    /// <summary>Dispatches a late update after application-controlled regular processing.</summary>
    /// <param name="elapsedSeconds">Non-negative elapsed time in seconds.</param>
    public void LateUpdate(float elapsedSeconds) => DispatchTimed(ScriptLifecycle.LateUpdate, elapsedSeconds);

    /// <inheritdoc/>
    public void Draw(SceneDrawContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!CanRunInMode(context.RuntimeMode))
        {
            _allowCleanupCallbacks = false;
            DeactivateAll(false);
            return;
        }

        if (EnableDrawCallback)
            Dispatch(ScriptLifecycle.Draw, new object?[] { context.ViewIndex, context.ViewCount });
    }

    /// <summary>Dispatches a custom event to enabled scripts in insertion order.</summary>
    /// <param name="name">Application-defined callback name, not a reserved lifecycle name.</param>
    /// <param name="arguments">Values explicitly exposed to the scripts.</param>
    /// <returns>The number of script callbacks invoked.</returns>
    public int InvokeEvent(string name, IReadOnlyList<object?> arguments)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(arguments);

        if (ScriptLifecycle.IsReserved(name))
            throw new ArgumentException("Lifecycle callbacks must use the dedicated component methods.", nameof(name));

        return Dispatch(name, arguments);
    }

    /// <summary>Releases all interpreter state and prevents further use of the component.</summary>
    public void Dispose()
    {
        if (_isDisposed)
            return;

        ThrowIfUnavailable();

        try
        {
            Unload();
        }
        finally
        {
            _scripts.Clear();
            _isDisposed = true;
        }
    }

    /// <summary>Checks the scene execution policy.</summary>
    /// <param name="mode">Current scene runtime mode.</param>
    /// <returns>True if automatic scene callbacks are permitted.</returns>
    private bool CanRunInMode(RuntimeMode mode) => mode == RuntimeMode.Game || AllowNonGameExecution;

    /// <summary>Dispatches a lifecycle callback containing only the elapsed time.</summary>
    /// <param name="name">Lifecycle callback name.</param>
    /// <param name="elapsedSeconds">Elapsed time in seconds.</param>
    private void DispatchTimed(string name, float elapsedSeconds)
    {
        if (!float.IsFinite(elapsedSeconds) || elapsedSeconds < 0f)
            throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));

        ThrowIfUnavailable();

        if (IsLoaded && _isEnabled && _scripts.Count > 0)
            Dispatch(name, new object?[] { elapsedSeconds });
    }

    /// <summary>Activates and dispatches callbacks for eligible attachments.</summary>
    /// <param name="name">Callback name.</param>
    /// <param name="arguments">Explicit callback arguments.</param>
    /// <returns>The number of callbacks actually invoked.</returns>
    private int Dispatch(string name, IReadOnlyList<object?> arguments)
    {
        ThrowIfUnavailable();

        if (!IsLoaded || !_isEnabled || _scripts.Count == 0)
            return 0;

        int invoked = 0;
        _allowCleanupCallbacks = true;
        _isDispatching = true;

        try
        {
            foreach (var script in _scripts)
            {
                if (script.EnsureActive(_service, _host) && script.TryInvoke(name, arguments))
                    invoked++;
            }
        }
        finally
        {
            _isDispatching = false;
        }

        return invoked;
    }

    /// <summary>Deactivates every attachment while retaining instances and collecting callback failures.</summary>
    /// <param name="notify">Whether to attempt disable callbacks, subject to host permission.</param>
    private void DeactivateAll(bool notify)
    {
        ThrowIfUnavailable();
        _isDispatching = true;
        List<Exception>? errors = null;

        try
        {
            foreach (var script in _scripts)
            {
                try
                {
                    script.Deactivate(notify);
                }
                catch (Exception error)
                {
                    (errors ??= new List<Exception>()).Add(error);
                }
            }
        }
        finally
        {
            _isDispatching = false;
        }

        if (errors != null)
            throw new AggregateException(errors);
    }

    /// <summary>Destroys every instance even if an individual interpreter cleanup fails.</summary>
    private void DestroyAll()
    {
        _isDispatching = true;
        List<Exception>? errors = null;

        try
        {
            foreach (var script in _scripts)
            {
                try
                {
                    script.Destroy(_allowCleanupCallbacks);
                }
                catch (Exception error)
                {
                    (errors ??= new List<Exception>()).Add(error);
                }
            }
        }
        finally
        {
            _isDispatching = false;
        }

        if (errors != null)
            throw new AggregateException(errors);
    }

    /// <summary>Rejects use after disposal and mutation during interpreter callbacks.</summary>
    private void ThrowIfUnavailable()
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        if (_isDispatching)
            throw new InvalidOperationException("The script component cannot be modified or dispatched from its own callback.");
    }
}
