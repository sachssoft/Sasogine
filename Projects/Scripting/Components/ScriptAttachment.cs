using System;
using System.Collections.Generic;

namespace Sachssoft.Engine.Scripting;

/// <summary>Represents one configured script on an owning component and its independent runtime state.</summary>
/// <remarks>The component owns the runtime instance; applications change enabled state through the component.</remarks>
public sealed class ScriptAttachment
{
    /// <summary>Tracks whether the current instance has received its first activation callback.</summary>
    private bool _hasStarted;

    /// <summary>Tracks whether the current instance is active.</summary>
    private bool _isActive;

    /// <summary>Stores the runtime instance owned by this attachment.</summary>
    private ScriptInstance? _instance;

    /// <summary>Creates an attachment without starting or loading its interpreter.</summary>
    /// <param name="definition">Authored script definition.</param>
    /// <param name="isEnabled">Initial attachment enable flag.</param>
    internal ScriptAttachment(ScriptDefinition definition, bool isEnabled)
    {
        Definition = definition;
        IsEnabled = isEnabled;
    }

    /// <summary>Gets the authored definition shared by this attachment.</summary>
    public ScriptDefinition Definition { get; }

    /// <summary>Gets the identifier unique within the owning component.</summary>
    public string Id => Definition.Id;

    /// <summary>Gets whether this attachment has been enabled by the application.</summary>
    public bool IsEnabled
    {
        get;
        internal set;
    }

    /// <summary>Gets the most recent fault; null until a failure is reported or after explicit reset.</summary>
    public ScriptDiagnostic? LastDiagnostic
    {
        get;
        internal set;
    }

    /// <summary>Gets whether this attachment has been stopped by a script fault.</summary>
    public bool IsFaulted => LastDiagnostic != null;

    /// <summary>Gets whether an interpreter instance has been created.</summary>
    public bool IsInstantiated => _instance != null;

    /// <summary>Gets whether the instance is currently active.</summary>
    public bool IsActive => _isActive;

    /// <summary>Creates and activates the instance when all relevant permissions allow execution.</summary>
    /// <param name="service">Instance creation service.</param>
    /// <param name="host">Restricted owning host.</param>
    /// <returns>True when the instance is ready for normal callbacks.</returns>
    internal bool EnsureActive(ScriptService service, IScriptHost host)
    {
        if (IsFaulted)
            return false;

        if (!IsEnabled || !host.IsScriptingEnabled)
        {
            Deactivate(host.IsScriptingEnabled);
            return false;
        }

        var instance = _instance;

        if (instance == null)
        {
            instance = service.CreateInstance(Definition, host);
            _instance = instance;
            InvokeCallback(instance, ScriptLifecycle.Awake, Array.Empty<object?>());
        }

        if (!host.IsScriptingEnabled)
        {
            Deactivate(false);
            return false;
        }

        if (!_isActive)
        {
            _isActive = true;
            InvokeCallback(instance, ScriptLifecycle.OnEnable, Array.Empty<object?>());
        }

        if (!host.IsScriptingEnabled)
        {
            Deactivate(false);
            return false;
        }

        if (!_hasStarted)
        {
            _hasStarted = true;
            InvokeCallback(instance, ScriptLifecycle.Start, Array.Empty<object?>());
        }

        if (!host.IsScriptingEnabled)
        {
            Deactivate(false);
            return false;
        }

        return true;
    }

    /// <summary>Invokes a normal callback on an active instance.</summary>
    /// <param name="name">Callback name.</param>
    /// <param name="arguments">Explicit callback arguments.</param>
    /// <returns>True when the callback exists and was invoked.</returns>
    internal bool TryInvoke(string name, IReadOnlyList<object?> arguments)
    {
        var instance = _instance;

        if (!_isActive || instance == null)
            return false;

        bool invoked = InvokeCallback(instance, name, arguments);

        if (!instance.Context.Host.IsScriptingEnabled)
            Deactivate(false);

        return invoked;
    }

    /// <summary>Deactivates the instance without discarding its runtime state.</summary>
    /// <param name="notify">Whether to attempt the optional disable callback, subject to host permission.</param>
    internal void Deactivate(bool notify)
    {
        if (!_isActive)
            return;

        _isActive = false;

        if (notify && _instance != null)
            InvokeCallback(_instance, ScriptLifecycle.OnDisable, Array.Empty<object?>());
    }

    /// <summary>Releases the runtime instance even when a cleanup callback fails.</summary>
    /// <param name="notify">Whether to attempt lifecycle callbacks before disposal, subject to host permission.</param>
    internal void Destroy(bool notify)
    {
        var instance = _instance;

        if (instance == null)
            return;

        var wasActive = _isActive;
        _instance = null;
        _isActive = false;
        _hasStarted = false;
        List<Exception>? errors = null;

        if (notify && wasActive)
        {
            try
            {
                InvokeCallback(instance, ScriptLifecycle.OnDisable, Array.Empty<object?>());
            }
            catch (Exception error)
            {
                (errors ??= new List<Exception>()).Add(error);
            }
        }

        if (notify)
        {
            try
            {
                InvokeCallback(instance, ScriptLifecycle.OnDestroy, Array.Empty<object?>());
            }
            catch (Exception error)
            {
                (errors ??= new List<Exception>()).Add(error);
            }
        }

        try
        {
            instance.Dispose();
        }
        catch (Exception error)
        {
            (errors ??= new List<Exception>()).Add(error is ScriptException ? error :
                new ScriptException(Definition, ScriptOperation.Dispose, error));
        }

        if (errors != null)
            throw new AggregateException(errors);
    }

    /// <summary>Invokes a callback while preserving its name in any interpreter failure.</summary>
    /// <param name="instance">Runtime instance.</param>
    /// <param name="name">Callback name.</param>
    /// <param name="arguments">Explicit invocation arguments.</param>
    /// <returns>True when the callback was invoked.</returns>
    private bool InvokeCallback(ScriptInstance instance, string name, IReadOnlyList<object?> arguments)
    {
        try
        {
            return instance.TryInvoke(name, arguments, out _);
        }
        catch (Exception error) when (error is not ScriptException)
        {
            throw new ScriptException(Definition, ScriptOperation.Callback, error, name);
        }
    }
}
