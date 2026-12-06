using Sachssoft.Engine.Components;
using System;
using System.Diagnostics.CodeAnalysis;

namespace Sachssoft.Engine.Scripting;

/// <summary>Coordinates registered script engines, application-owned source resolution and instance creation.</summary>
/// <remarks>
/// The service does not create interpreters implicitly or own the instances returned to components and other callers.
/// The application registers its supported engines and is responsible for disposing their instances.
/// </remarks>
public sealed class ScriptService : IComponentService
{
    /// <summary>Creates an optional scripting service with externally configured engines and source resolution.</summary>
    /// <param name="engines">Registry of supported script runtimes.</param>
    /// <param name="sourceResolver">Optional resolver for external script references.</param>
    public ScriptService(ScriptEngineRegistry engines, IScriptSourceResolver? sourceResolver = null)
    {
        ArgumentNullException.ThrowIfNull(engines);

        Engines = engines;
        SourceResolver = sourceResolver;
    }

    /// <summary>Gets the registry used to locate supported language runtimes.</summary>
    public ScriptEngineRegistry Engines { get; }

    /// <summary>Gets the application-owned external script resolver, when supplied.</summary>
    public IScriptSourceResolver? SourceResolver { get; }

    /// <summary>Creates a new independent runtime instance from an authored script definition.</summary>
    /// <param name="definition">Source or binary script definition.</param>
    /// <param name="host">Restricted application host.</param>
    /// <returns>The caller-owned runtime instance.</returns>
    /// <exception cref="InvalidOperationException">The host is disabled or an external reference lacks a resolver.</exception>
    /// <remarks>Missing engines, unsupported formats and interpreter failures are reported through exceptions.</remarks>
    public ScriptInstance CreateInstance(ScriptDefinition definition, IScriptHost host)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(host);

        if (!host.IsScriptingEnabled)
            throw new InvalidOperationException("Scripting is disabled for this host.");

        var engine = Engines.Get(definition.EngineId);
        var data = ResolveSupportedData(definition, engine);
        var context = new ScriptContext(definition, host);

        return engine.CreateInstance(data, context);
    }

    /// <summary>Creates an instance only when the host permits execution.</summary>
    /// <param name="definition">Script definition.</param>
    /// <param name="host">Restricted application host.</param>
    /// <param name="instance">The caller-owned instance, or null if the host is disabled.</param>
    /// <returns>True if an instance was created; false if scripting is disabled.</returns>
    /// <remarks>Configuration, source resolution and interpreter errors still propagate to the caller.</remarks>
    public bool TryCreateInstance(ScriptDefinition definition, IScriptHost host, [NotNullWhen(true)] out ScriptInstance? instance)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(host);
        instance = null;

        if (!host.IsScriptingEnabled)
            return false;

        instance = CreateInstance(definition, host);
        return true;
    }

    /// <summary>Compiles a source script for export without creating a runtime instance or modifying the definition.</summary>
    /// <param name="definition">Source script to compile.</param>
    /// <returns>Engine-specific binary data compatible with the selected runtime.</returns>
    /// <exception cref="ArgumentException">The definition contains binary data.</exception>
    /// <exception cref="InvalidOperationException">The selected engine has no compiler or rejects the compiled format.</exception>
    public ScriptData Compile(ScriptDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        if (definition.Source.Format != ScriptDataFormat.Source)
            throw new ArgumentException("Only a source script can be compiled.", nameof(definition));

        var engine = Engines.Get(definition.EngineId);
        var compiler = engine.Compiler ?? throw new InvalidOperationException($"Script engine '{engine.Id}' does not provide a compiler.");
        var data = definition.Source.Resolve(SourceResolver);
        var compiled = compiler.Compile(data);

        if (!engine.SupportsFormat(compiled.Format, compiled.FormatVersion))
            throw new InvalidOperationException($"Compiled data is not supported by script engine '{engine.Id}'.");

        return compiled;
    }

    /// <summary>Checks format compatibility and resolves the script payload.</summary>
    /// <param name="definition">Authored script definition.</param>
    /// <param name="engine">Selected runtime implementation.</param>
    /// <returns>The immutable resolved script data.</returns>
    private ScriptData ResolveSupportedData(ScriptDefinition definition, ScriptEngine engine)
    {
        var source = definition.Source;

        if (!engine.SupportsFormat(source.Format, source.FormatVersion))
            throw new ArgumentException($"Script engine '{engine.Id}' does not support the script format or version.", nameof(definition));

        return source.Resolve(SourceResolver);
    }
}
