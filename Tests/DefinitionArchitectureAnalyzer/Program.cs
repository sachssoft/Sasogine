using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Sachssoft.Sasogine.Analyzers;
using System.Collections.Immutable;

namespace Sachssoft.Sasogine.DefinitionArchitectureAnalyzerTests;

/// <summary>
/// Runs independent compiler and analyzer regression cases without referencing engine projects.
/// </summary>
internal static class Program
{
    /// <summary>The compiler switches shared by all test compilations.</summary>
    private static readonly CSharpCompilationOptions CompilationOptions = new(OutputKind.DynamicallyLinkedLibrary,
        nullableContextOptions: NullableContextOptions.Enable);

    /// <summary>The parser settings used for fixtures, including conditional suppression attributes.</summary>
    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Preview,
        preprocessorSymbols: ["CODE_ANALYSIS"]);

    /// <summary>The actual analyzer under test.</summary>
    private static readonly DefinitionArchitectureAnalyzer Analyzer = new();

    /// <summary>The platform references and compiled engine-contract reference used by the fixtures.</summary>
    private static readonly ImmutableArray<MetadataReference> References = CreateReferences();

    /// <summary>The number of test cases that produced unexpected diagnostics or compilation failures.</summary>
    private static int _failed;

    /// <summary>The number of test cases that produced all expected diagnostics.</summary>
    private static int _passed;

    /// <summary>Minimal engine contracts compiled into a separate reference assembly for the tests.</summary>
    private const string ContractSource = """
        namespace Sachssoft.Engine
        {
            public interface IDefinition { }
            public interface IApplicationContext { }
            public abstract class GameApplicationBase { }
        }
        namespace Sachssoft.Engine.Components
        {
            public interface IComponentService { }
        }
        namespace Sachssoft.Engine.Scenes
        {
            public interface IScene { }
        }
        namespace Sachssoft.Engine.Components.Definitions
        {
            [System.AttributeUsage(System.AttributeTargets.Property)]
            public sealed class DefinitionMemberAttribute : System.Attribute { }
            public interface IDefinitionCloneable : IDefinition { IDefinition Clone(); }
            public interface IDefinitionResettable : IDefinition { void Reset(); }
            public interface IDefinitionSettingsCopyable : IDefinition { void CopySettingsFrom(IDefinition source); }
            public interface IDefinitionProperty { }
            public interface IDefinitionMetadata : IDefinition
            {
                static abstract IDefinitionProperty GetProperty(string name);
                static abstract System.Collections.Generic.IReadOnlyList<IDefinitionProperty> GetProperties();
            }
        }
        namespace Sachssoft.Engine.Properties
        {
            public sealed class CustomPropertyCollection { }
            public interface ICustomPropertyProvider
            {
                bool AreCustomPropertiesEnabled { get; set; }
                bool IsScriptingEnabled { get; set; }
                CustomPropertyCollection? CustomProperties { get; }
                CustomPropertyCollection GetOrCreateCustomProperties();
            }
        }
        namespace TestGame.Serialization
        {
            public sealed class FormatReader { }
        }
        """;

    /// <summary>The default paths of the independent definition fixtures.</summary>
    private const string DefinitionPath = "TestGame/Definitions/Fixture.cs";

    /// <summary>Executes all regression cases and exits with a nonzero code if any fail.</summary>
    /// <returns>Zero on success, otherwise one.</returns>
    private static async Task<int> Main()
    {
        await Check("Properties, defaults, constructor and Math.Clamp", """
            using Sachssoft.Engine;
            namespace TestGame.Definitions;
            public sealed class LevelDefinition : IDefinition
            {
                private int _size;
                public LevelDefinition(int size) { Size = size; }
                public int Size { get => _size; set => _size = System.Math.Clamp(value, 8, 255); }
                public int Minimum { get; set; } = System.Math.Min(8, 10);
                public int Maximum { get; set; } = System.Math.Max(8, 10);
            }
            """, []);

        await Check("Object overrides", """
            namespace TestGame.Definitions;
            public sealed class ValueDefinition
            {
                public int Value { get; set; }
                public override bool Equals(object? other) => other is ValueDefinition item && item.Value == Value;
                public override int GetHashCode() => Value.GetHashCode();
                public override string ToString() => Value.ToString();
            }
            """, []);

        await Check("Actual clone, reset and copy contracts", """
            using Sachssoft.Engine;
            using Sachssoft.Engine.Components.Definitions;
            namespace TestGame.Definitions;
            public sealed class ValueDefinition : IDefinitionCloneable, IDefinitionResettable, IDefinitionSettingsCopyable
            {
                public int Value { get; set; }
                public IDefinition Clone() => new ValueDefinition { Value = Value };
                public void Reset() => Value = 0;
                void IDefinitionSettingsCopyable.CopySettingsFrom(IDefinition source) => Value = ((ValueDefinition)source).Value;
            }
            """, []);

        await Check("Inherited system method override", """
            using Sachssoft.Engine;
            using Sachssoft.Engine.Components.Definitions;
            namespace TestGame.Definitions;
            public class BaseDefinition : IDefinitionCloneable
            {
                public virtual IDefinition Clone() => new BaseDefinition();
            }
            public sealed class DerivedDefinition : BaseDefinition
            {
                public override IDefinition Clone() => new DerivedDefinition();
            }
            """, []);

        await Check("Static abstract metadata contracts", """
            using Sachssoft.Engine.Components.Definitions;
            namespace TestGame.Definitions;
            public sealed class MetadataDefinition : IDefinitionMetadata
            {
                public int Value { get; set; }
                public static IDefinitionProperty GetProperty(string name) => throw new System.Collections.Generic.KeyNotFoundException(name);
                public static System.Collections.Generic.IReadOnlyList<IDefinitionProperty> GetProperties() => System.Array.Empty<IDefinitionProperty>();
            }
            """, []);

        await Check("Existing custom property storage contract", """
            using Sachssoft.Engine;
            using Sachssoft.Engine.Properties;
            namespace TestGame.Definitions;
            public sealed class StorageDefinition : IDefinition, ICustomPropertyProvider
            {
                private CustomPropertyCollection? _properties;
                public bool AreCustomPropertiesEnabled { get; set; }
                public bool IsScriptingEnabled { get; set; }
                public CustomPropertyCollection? CustomProperties => _properties;
                public CustomPropertyCollection GetOrCreateCustomProperties() => _properties ??= new();
            }
            """, []);

        await Check("Fake system method names are rejected", """
            using Sachssoft.Engine;
            namespace TestGame.Definitions;
            public sealed class FakeDefinition : IDefinition
            {
                public FakeDefinition Clone() => new();
                public void Reset() { }
                public void CopySettingsFrom(IDefinition source) { }
                public int GetProperty(string name) => 0;
                public int GetProperties() => 0;
                public object GetOrCreateCustomProperties() => new();
            }
            """, [("SASDEF001", 6)]);

        await Check("Fake interface does not authorize Clone", """
            namespace TestGame.Definitions;
            public interface IFakeClone { object Clone(); }
            public sealed class FakeDefinition : IFakeClone
            {
                public object Clone() => new();
            }
            """, [("SASDEF001", 1)]);

        await Check("Unauthorized overload of authorized method", """
            using Sachssoft.Engine;
            using Sachssoft.Engine.Components.Definitions;
            namespace TestGame.Definitions;
            public sealed class CloneDefinition : IDefinitionCloneable
            {
                public IDefinition Clone() => new CloneDefinition();
                public IDefinition Clone(int mode) => new CloneDefinition();
            }
            """, [("SASDEF001", 1)]);

        await Check("All method accessibilities and static helpers", """
            namespace TestGame.Definitions;
            public class BadDefinition
            {
                public void Validate() { }
                protected void Calculate() { }
                internal void Reload() { }
                private void Helper() { }
                private static void StaticHelper() { }
            }
            """, [("SASDEF001", 5)]);

        await Check("VectorArcSegment method pattern", """
            using Sachssoft.Engine;
            using System.Numerics;
            namespace TestGame.Definitions;
            public abstract class VectorArcSegmentDefinitionBase : IDefinition
            {
                public Vector2 CurveAxisX { get; set; } = Vector2.UnitX;
                public Vector2 CurveAxisY { get; set; } = Vector2.UnitY;
                internal Matrix4x4 GetCurveTransform() => Matrix4x4.Identity;
                internal void SetCurveTransform(Matrix4x4 transform) { }
                internal static bool IsValidCurveTransform(Matrix4x4 transform) => true;
                internal static float GetCurveSampleLength(float sampleLength, Matrix4x4 transform) => sampleLength;
                internal static void TransformCurveVertices(Vector2[] vertices, Vector2 origin, Matrix4x4 transform) { }
            }
            """, [("SASDEF001", 5)]);

        await Check("Local function inside property", """
            namespace TestGame.Definitions;
            public sealed class HiddenDefinition
            {
                public int Value
                {
                    get { int Helper() => 5; return Helper(); }
                }
            }
            """, [("SASDEF005", 1)]);

        await Check("Lambda inside property", """
            namespace TestGame.Definitions;
            public sealed class HiddenDefinition
            {
                public int Value
                {
                    get { System.Func<int> helper = () => 5; return helper(); }
                }
            }
            """, [("SASDEF005", 1)]);

        await Check("Anonymous delegate inside property", """
            namespace TestGame.Definitions;
            public sealed class HiddenDefinition
            {
                public int Value
                {
                    get { System.Func<int> helper = delegate { return 5; }; return helper(); }
                }
            }
            """, [("SASDEF005", 1)]);

        await Check("Partial declaration outside Definitions", [
            (DefinitionPath, """
                using Sachssoft.Engine;
                namespace TestGame.Definitions;
                public sealed partial class ConfigDefinition : IDefinition { public int Value { get; set; } }
                """),
            ("TestGame/Components/ConfigDefinition.Helpers.cs", """
                namespace TestGame.Definitions;
                public sealed partial class ConfigDefinition { private void HiddenHelper() { } }
                """)
            ], [("SASDEF001", 1), ("SASDEF002", 1)]);

        await Check("Renamed definition retains marker", """
            using Sachssoft.Engine;
            namespace TestGame.Definitions;
            public sealed class RenamedConfig : IDefinition { private void Helper() { } }
            """, [("SASDEF001", 1)]);

        await Check("Renamed definition retains member metadata", """
            using Sachssoft.Engine.Components.Definitions;
            namespace TestGame.Definitions;
            public sealed class RenamedConfig
            {
                [DefinitionMember] public int Value { get; set; }
                private void Helper() { }
            }
            """, [("SASDEF001", 1)]);

        await Check("Inherited definition remains recognized after renaming", """
            namespace TestGame.Definitions;
            public class BaseDefinition { public int Value { get; set; } }
            public sealed class RenamedConfig : BaseDefinition { private void Helper() { } }
            """, [("SASDEF001", 1)]);

        await Check("Definition outside directory and namespace is only a warning", [
            ("TestGame/Components/LevelDefinition.cs", """
                namespace TestGame.Components;
                public sealed class LevelDefinition { public int Value { get; set; } }
                """)], [("SASDEF002", 1)]);

        await Check("Incorrect member order is only a warning", """
            namespace TestGame.Definitions;
            public sealed class ValueDefinition
            {
                public int Value => _value;
                private int _value = 1;
            }
            """, [("SASDEF003", 1)]);

        await Check("Ordinary runtime component is unaffected", [
            ("TestGame/Components/LevelController.cs", """
                namespace TestGame.Components;
                public sealed class LevelController { public void Update() { } private void Helper() { } }
                """)], []);

        await Check("Public fields, events, operators and nested helpers are rejected", """
            namespace TestGame.Definitions;
            public sealed class BadDefinition
            {
                public int Value;
                public event System.Action? Changed;
                public static BadDefinition operator +(BadDefinition value) => value;
                private sealed class HiddenHelper { }
            }
            """, [("SASDEF001", 4)]);

        await Check("Static constructor and finalizer are rejected", """
            namespace TestGame.Definitions;
            public sealed class BadDefinition
            {
                static BadDefinition() { }
                ~BadDefinition() { }
            }
            """, [("SASDEF001", 2)]);

        await Check("Direct persistence dependency", """
            namespace TestGame.Definitions;
            public sealed class BadDefinition
            {
                public TestGame.Serialization.FormatReader? Reader { get; set; }
            }
            """, [("SASDEF004", -1)]);

        await Check("Direct file access", """
            namespace TestGame.Definitions;
            public sealed class BadDefinition
            {
                public string Value => System.IO.File.ReadAllText("data.txt");
            }
            """, [("SASDEF004", -1)]);

        await Check("Runtime service dependency", """
            using Sachssoft.Engine.Components;
            namespace TestGame.Definitions;
            public sealed class BadDefinition
            {
                public IComponentService? Service { get; set; }
            }
            """, [("SASDEF004", -1)]);

        await Check("Generated source cannot conceal helpers", [
            ("TestGame/Definitions/ConfigDefinition.g.cs", """
                // <auto-generated/>
                namespace TestGame.Definitions;
                public sealed class ConfigDefinition { private void Helper() { } }
                """)], [("SASDEF001", 1)]);

        await Check("Pragma cannot suppress mandatory diagnostic", """
            #pragma warning disable SASDEF001
            namespace TestGame.Definitions;
            public sealed class ConfigDefinition { private void Helper() { } }
            #pragma warning restore SASDEF001
            """, [("SASDEF001", 1)]);

        await Check("SuppressMessage on a method cannot make the build pass", """
            namespace TestGame.Definitions;
            public sealed class ConfigDefinition
            {
                [System.Diagnostics.CodeAnalysis.SuppressMessage("Architecture", "SASDEF001")]
                private void Helper() { }
            }
            """, [("SASDEF001", 1)], expectGuard: true);

        await Check("Assembly-wide suppression cannot make the build pass", """
            [assembly: System.Diagnostics.CodeAnalysis.SuppressMessage("Architecture", "SASDEF001")]
            namespace TestGame.Definitions;
            public sealed class ConfigDefinition { private void Helper() { } }
            """, [("SASDEF001", 1)], expectGuard: true);

        await Check("Targeted global suppression cannot make the build pass", """
            [assembly: System.Diagnostics.CodeAnalysis.SuppressMessage("Architecture", "SASDEF001",
                Scope = "member", Target = "~M:TestGame.Definitions.ConfigDefinition.Helper")]
            namespace TestGame.Definitions;
            public sealed class ConfigDefinition { private void Helper() { } }
            """, [("SASDEF001", 1)], expectGuard: true);

        await Check("Module-level suppression is rejected", """
            [module: System.Diagnostics.CodeAnalysis.SuppressMessage("Architecture", "SASDEF001")]
            namespace TestGame.Definitions;
            public sealed class ConfigDefinition { public int Value { get; set; } }
            """, [], expectGuard: true);

        await Check("Alias, named argument and constant diagnostic identifier", """
            using Suppression = System.Diagnostics.CodeAnalysis.SuppressMessageAttribute;
            namespace TestGame.Components;
            [Suppression(checkId: DiagnosticIds.Required, category: "Architecture")]
            public sealed class LevelController { }
            internal static class DiagnosticIds { public const string Required = "SASDEF" + "004: Invalid dependency"; }
            """, [], expectGuard: true);

        await Check("UnconditionalSuppressMessage is rejected", """
            namespace TestGame.Definitions;
            [System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessage("Architecture", "SASDEF005")]
            public sealed class ConfigDefinition { public int Value { get; set; } }
            """, [], expectGuard: true);

        await Check("Suppression of the guard itself and compiler error cannot make the build pass", """
            #pragma warning disable SASDEF001, SASDEF006, CS1029
            [assembly: System.Diagnostics.CodeAnalysis.SuppressMessage("Architecture", "SASDEF001")]
            [assembly: System.Diagnostics.CodeAnalysis.SuppressMessage("Architecture", "SASDEF006")]
            [assembly: System.Diagnostics.CodeAnalysis.SuppressMessage("Compiler", "CS1029")]
            namespace TestGame.Definitions;
            public sealed class ConfigDefinition { private void Helper() { } }
            """, [("SASDEF001", 1)], expectGuard: true);

        await Check("Suppressing only the guard is itself forbidden", """
            [assembly: System.Diagnostics.CodeAnalysis.SuppressMessage("Architecture", "SASDEF006")]
            namespace TestGame.Definitions;
            public sealed class ConfigDefinition { public int Value { get; set; } }
            """, [], expectGuard: true);

        await Check("Unrelated suppressions are accepted by the guard", """
            namespace TestGame.Definitions;
            [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "IDE0001")]
            public sealed class ConfigDefinition { public int Value { get; set; } }
            """, []);

        await Check("User-defined attribute with the same short name is not a real suppression", """
            namespace TestGame.Definitions;
            public sealed class SuppressMessageAttribute : System.Attribute
            {
                public SuppressMessageAttribute(string category, string checkId) { }
            }
            public sealed class ConfigDefinition
            {
                [SuppressMessage("Architecture", "SASDEF001")]
                private void Helper() { }
            }
            """, [("SASDEF001", 1)]);

        await Check("Dependency suppression cannot make the build pass", """
            namespace TestGame.Definitions;
            public sealed class ConfigDefinition
            {
                [System.Diagnostics.CodeAnalysis.SuppressMessage("Architecture", "SASDEF004")]
                public TestGame.Serialization.FormatReader? Reader { get; set; }
            }
            """, [("SASDEF004", -1)], expectGuard: true);

        await Check("Hidden helper suppression cannot make the build pass", """
            namespace TestGame.Definitions;
            public sealed class ConfigDefinition
            {
                [System.Diagnostics.CodeAnalysis.SuppressMessage("Architecture", "SASDEF005")]
                public int Value { get { int Helper() => 5; return Helper(); } }
            }
            """, [("SASDEF005", 1)], expectGuard: true);

        var suppressMandatory = CompilationOptions.WithSpecificDiagnosticOptions(
            ImmutableDictionary<string, ReportDiagnostic>.Empty
                .Add("SASDEF001", ReportDiagnostic.Suppress)
                .Add("SASDEF004", ReportDiagnostic.Suppress)
                .Add("SASDEF005", ReportDiagnostic.Suppress));
        await Check("Compiler diagnostic options cannot suppress mandatory errors", [
            (DefinitionPath, """
                namespace TestGame.Definitions;
                public sealed class BadDefinition
                {
                    public TestGame.Serialization.FormatReader? Reader { get; set; }
                    public int Value { get { int Helper() => 5; return Helper(); } }
                    private void Helper() { }
                }
                """)], [("SASDEF001", 1), ("SASDEF004", -1), ("SASDEF005", 1)], suppressMandatory);

        var suppressGuard = CompilationOptions.WithSpecificDiagnosticOptions(
            ImmutableDictionary<string, ReportDiagnostic>.Empty
                .Add("SASDEF001", ReportDiagnostic.Suppress)
                .Add("SASDEF006", ReportDiagnostic.Suppress)
                .Add("CS1029", ReportDiagnostic.Suppress));
        await Check("Compiler settings cannot suppress the generated blocking error", [
            (DefinitionPath, """
                [assembly: System.Diagnostics.CodeAnalysis.SuppressMessage("Architecture", "SASDEF001")]
                [assembly: System.Diagnostics.CodeAnalysis.SuppressMessage("Architecture", "SASDEF006")]
                namespace TestGame.Definitions;
                public sealed class ConfigDefinition { private void Helper() { } }
                """)], [("SASDEF001", 1)], suppressGuard, expectGuard: true);

        var downgradeMandatory = CompilationOptions.WithSpecificDiagnosticOptions(
            ImmutableDictionary<string, ReportDiagnostic>.Empty.Add("SASDEF001", ReportDiagnostic.Warn));
        await Check("Compiler diagnostic options cannot downgrade mandatory errors", [
            (DefinitionPath, """
                namespace TestGame.Definitions;
                public sealed class BadDefinition { private void Helper() { } }
                """)], [("SASDEF001", 1)], downgradeMandatory);

        var warningsAsErrors = CompilationOptions.WithGeneralDiagnosticOption(ReportDiagnostic.Error);
        await Check("Structure warnings remain warnings under TreatWarningsAsErrors", [
            ("TestGame/Components/LevelDefinition.cs", """
                namespace TestGame.Components;
                public sealed class LevelDefinition
                {
                    public int Value => _value;
                    private int _value = 1;
                }
                """)], [("SASDEF002", 1), ("SASDEF003", 1)], warningsAsErrors);

        Console.WriteLine($"{_passed} passed, {_failed} failed.");
        return _failed == 0 ? 0 : 1;
    }

    /// <summary>Creates a test-only metadata reference from the minimal engine contracts.</summary>
    /// <returns>Platform and engine-contract references.</returns>
    private static ImmutableArray<MetadataReference> CreateReferences()
    {
        var paths = (string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ??
            throw new InvalidOperationException("The platform assembly list is missing.");
        var references = paths.Split(Path.PathSeparator)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToImmutableArray();
        var contract = CSharpCompilation.Create("DefinitionAnalyzerTestContracts",
            [CSharpSyntaxTree.ParseText(ContractSource, ParseOptions)], references, CompilationOptions);
        using var stream = new MemoryStream();
        var result = contract.Emit(stream);

        if (!result.Success)
            throw new InvalidOperationException("Test contracts did not compile: " + string.Join(Environment.NewLine, result.Diagnostics));

        return references.Add(MetadataReference.CreateFromImage(stream.ToArray()));
    }

    /// <summary>Checks an individual definition fixture at the recommended source location.</summary>
    /// <param name="name">The name displayed for the test case.</param>
    /// <param name="source">The C# source fixture.</param>
    /// <param name="expected">Expected diagnostics and their counts. A negative count permits one or more occurrences.</param>
    /// <param name="expectGuard">Whether the suppression guard must generate a blocking compiler error.</param>
    /// <returns>A task that completes after the test has been evaluated.</returns>
    private static Task Check(string name, string source, (string Id, int Count)[] expected, bool expectGuard = false) =>
        Check(name, [(DefinitionPath, source)], expected, expectGuard: expectGuard);

    /// <summary>Compiles source fixtures, runs the actual analyzer and checks diagnostics, counts and severities.</summary>
    /// <param name="name">The name displayed for the test case.</param>
    /// <param name="sources">The source paths and C# source fixtures.</param>
    /// <param name="expected">Expected diagnostics and their counts. A negative count permits one or more occurrences.</param>
    /// <param name="options">Optional compiler settings for diagnostic configuration tests.</param>
    /// <param name="expectGuard">Whether the suppression guard must generate a blocking compiler error.</param>
    /// <returns>A task that completes after the test has been evaluated.</returns>
    private static async Task Check(string name, (string Path, string Source)[] sources,
        (string Id, int Count)[] expected, CSharpCompilationOptions? options = null, bool expectGuard = false)
    {
        try
        {
            var trees = sources.Select(source => CSharpSyntaxTree.ParseText(source.Source, ParseOptions, source.Path));
            var compilation = CSharpCompilation.Create("DefinitionAnalyzerFixture", trees, References, options ?? CompilationOptions);
            var compilerErrors = compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToArray();

            if (compilerErrors.Length != 0)
                throw new InvalidOperationException("Fixture does not compile: " + string.Join(Environment.NewLine, compilerErrors.AsEnumerable()));

            GeneratorDriver driver = CSharpGeneratorDriver.Create(
                [new DefinitionSuppressionGuardGenerator().AsSourceGenerator()], parseOptions: ParseOptions);
            driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out var outputCompilation, out var generatorDiagnostics);
            var generatedErrors = outputCompilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error).ToArray();
            var generatedTrees = driver.GetRunResult().GeneratedTrees;

            if (generatorDiagnostics.Any(diagnostic => diagnostic.Id != "SASDEF006" || diagnostic.Severity != DiagnosticSeverity.Error || !diagnostic.Location.IsInSource))
                throw new InvalidOperationException("Unexpected generator diagnostic: " + string.Join(", ", generatorDiagnostics));

            if (expectGuard)
            {
                if (generatedTrees.Length != 1 || generatedErrors.Length != 1 || generatedErrors[0].Id != "CS1029" ||
                    !generatedErrors[0].GetMessage().Contains("SASDEF006", StringComparison.Ordinal) || generatedErrors[0].IsSuppressed)
                    throw new InvalidOperationException("Expected the non-suppressible SASDEF006 compiler error: " + string.Join(", ", generatedErrors.AsEnumerable()));
            }
            else if (generatedTrees.Length != 0 || generatorDiagnostics.Length != 0 || generatedErrors.Length != 0)
            {
                throw new InvalidOperationException("Unexpected suppression guard output: " + string.Join(", ", generatedErrors.AsEnumerable()));
            }

            var analyzerOptions = new CompilationWithAnalyzersOptions(
                new AnalyzerOptions(ImmutableArray<AdditionalText>.Empty), null, true, false, true);
            var diagnostics = await outputCompilation.WithAnalyzers(ImmutableArray.Create<DiagnosticAnalyzer>(Analyzer), analyzerOptions)
                .GetAnalyzerDiagnosticsAsync();
            var expectedById = expected.ToDictionary(item => item.Id, item => item.Count);
            var actualById = diagnostics.GroupBy(diagnostic => diagnostic.Id).ToDictionary(group => group.Key, group => group.Count());

            foreach (var diagnostic in diagnostics)
            {
                var severity = diagnostic.Id is "SASDEF002" or "SASDEF003" ? DiagnosticSeverity.Warning : DiagnosticSeverity.Error;

                if (!expectedById.ContainsKey(diagnostic.Id) || diagnostic.Severity != severity ||
                    (diagnostic.IsSuppressed && !expectGuard) || !diagnostic.Location.IsInSource)
                    throw new InvalidOperationException($"Unexpected diagnostic: {diagnostic} (suppressed: {diagnostic.IsSuppressed}).");
            }

            foreach (var (id, count) in expected)
            {
                actualById.TryGetValue(id, out int actualCount);

                if (count < 0 ? actualCount == 0 : actualCount != count)
                    throw new InvalidOperationException($"Expected {id} count {count}, received {actualCount}: {string.Join(", ", diagnostics)}");
            }

            _passed++;
            Console.WriteLine($"PASS {name}");
        }
        catch (Exception exception)
        {
            _failed++;
            Console.Error.WriteLine($"FAIL {name}: {exception.Message}");
        }
    }
}
