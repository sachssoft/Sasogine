namespace Sachssoft.Engine.Scripting;

/// <summary>Defines common optional lifecycle callback names shared by all script runtimes.</summary>
public static class ScriptLifecycle
{
    /// <summary>Called once after an instance is created.</summary>
    public const string Awake = nameof(Awake);

    /// <summary>Called for an enabled instance during optional scene drawing.</summary>
    public const string Draw = nameof(Draw);

    /// <summary>Called for an enabled instance during an application-owned fixed update.</summary>
    public const string FixedUpdate = nameof(FixedUpdate);

    /// <summary>Called for an enabled instance during an application-owned late update.</summary>
    public const string LateUpdate = nameof(LateUpdate);

    /// <summary>Called before a permitted active instance is destroyed.</summary>
    public const string OnDestroy = nameof(OnDestroy);

    /// <summary>Called when an active instance is deactivated while its host permits execution.</summary>
    public const string OnDisable = nameof(OnDisable);

    /// <summary>Called when an instance becomes active.</summary>
    public const string OnEnable = nameof(OnEnable);

    /// <summary>Called once before the first normal callback of an active instance.</summary>
    public const string Start = nameof(Start);

    /// <summary>Called for an enabled instance during a regular update.</summary>
    public const string Update = nameof(Update);

    /// <summary>Checks whether a name is reserved for lifecycle dispatch.</summary>
    /// <param name="name">Name to check.</param>
    /// <returns>True when the name is a standard lifecycle callback.</returns>
    public static bool IsReserved(string name) =>
        name is Awake or Draw or FixedUpdate or LateUpdate or OnDestroy or OnDisable or OnEnable or Start or Update;
}
