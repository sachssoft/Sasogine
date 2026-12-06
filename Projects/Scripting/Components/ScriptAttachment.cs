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
        if (!IsEnabled || !host.IsScriptingEnabled)
        {
            Deactivate(host.IsScriptingEnabled);
            return false;
        }

        try
        {
            var instance = _instance;

            if (instance == null)
            {
                instance = service.CreateInstance(Definition, host);
                _instance = instance;
                instance.TryInvoke(ScriptLifecycle.Awake, Array.Empty<object?>(), out _);
            }

            if (!host.IsScriptingEnabled)
            {
                Deactivate(false);
                return false;
            }

            if (!_isActive)
            {
                _isActive = true;
                instance.TryInvoke(ScriptLifecycle.OnEnable, Array.Empty<object?>(), out _);
            }

            if (!host.IsScriptingEnabled)
            {
                Deactivate(false);
                return false;
            }

            if (!_hasStarted)
            {
                _hasStarted = true;
                instance.TryInvoke(ScriptLifecycle.Start, Array.Empty<object?>(), out _);
            }

            if (!host.IsScriptingEnabled)
            {
                Deactivate(false);
                return false;
            }

            return true;
        }
        catch (Exception error)
        {
            try
            {
                Destroy(false);
            }
            catch (Exception cleanupError)
            {
                throw new AggregateException(error, cleanupError);
            }

            throw;
        }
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

        bool invoked = instance.TryInvoke(name, arguments, out _);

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
            _instance.TryInvoke(ScriptLifecycle.OnDisable, Array.Empty<object?>(), out _);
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
                instance.TryInvoke(ScriptLifecycle.OnDisable, Array.Empty<object?>(), out _);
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
                instance.TryInvoke(ScriptLifecycle.OnDestroy, Array.Empty<object?>(), out _);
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
            (errors ??= new List<Exception>()).Add(error);
        }

        if (errors != null)
            throw new AggregateException(errors);
    }
}
