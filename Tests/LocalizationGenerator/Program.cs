using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sachssoft.Engine.Resources.Localization;
using Sachssoft.Sasogine.Analyzers;
using Sachssoft.Sasogine.LocalizationGeneratorTests;
using System.Collections.Immutable;

var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
    .Append(typeof(LocalizedTextEntry).Assembly.Location)
    .Distinct(StringComparer.OrdinalIgnoreCase)
    .Select(path => MetadataReference.CreateFromFile(path)).ToArray();
var compilation = CSharpCompilation.Create("GeneratorConsumer", references: references,
    options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

const string template = """
<dictionary name="Game" language="en" namespace="Consumer.Keys">
  <item name="welcome"> Hello &amp; welcome </item>
  <section name="menus"><section name="main">
    <item name="menu.title">Main Menu</item>
    <asset name="menu.logo" source="file">Images/logo.png</asset>
  </section></section>
</dictionary>
""";
var good = Run(template, """<dictionary name="Game" language="de"><item name="menu.title">Men�</item></dictionary>""");
Require(good.Diagnostics.Length == 0, "Valid flat translation failed.");
Require(good.GeneratedTrees.Length == 1, "Expected one generated file.");
string code = good.GeneratedTrees[0].ToString();
Require(code.Contains("namespace Consumer.Keys;") && code.Contains("class Menus") && code.Contains("class Main"),
    "Namespace or nested sections changed.");
Require(code.Contains("menu.title") && code.Contains(" Hello & welcome "),
    "Runtime key or verbatim fallback changed.");
Require(code.Contains("new global::Sachssoft.Engine.Resources.Sources.LocalFileSource") && code.Contains("Images/logo.png"),
    "Asset fallback did not instantiate the concrete source.");
CheckDiagnostic("<dictionary", "SASLOC001");
CheckDiagnostic("""<dictionary name="Game"/>""", "SASLOC002");
CheckDiagnostic("""<dictionary name="Game" language="en"><item name="x">a</item><item name="x">b</item></dictionary>""", "SASLOC003");
CheckDiagnostic("""<dictionary name="Game" language="en"><item name="a.b">a</item><item name="a-b">b</item></dictionary>""", "SASLOC004");
CheckDiagnostic(template.Replace("""source="file" """.TrimEnd(), """source="unknown" """.TrimEnd()), "SASLOC006");
CheckDiagnostic(template, "SASLOC007", """<dictionary name="Game" language="de"><item name="unknown">x</item></dictionary>""");
CheckDiagnostic(template, "SASLOC007", """<dictionary name="Game" language="de"><item name="menu.logo">x</item></dictionary>""");
CheckDiagnostic("""<!DOCTYPE dictionary [<!ENTITY x SYSTEM "file:///untrusted">]><dictionary name="Game" language="en">&x;</dictionary>""", "SASLOC001");
var duplicate = Run(template, null, new TestInput("other.xdlt", template));
Require(duplicate.Diagnostics.Any(d => d.Id == "SASLOC005"), "Duplicate dictionaries were accepted.");
var conflict = compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText("namespace Consumer.Keys; public class GameKeys {}"));
var collisionDriver = Driver(new TestInput("game.xdlt", template)).RunGenerators(conflict);
Require(collisionDriver.GetRunResult().Diagnostics.Any(d => d.Id == "SASLOC008"), "Existing type collision was accepted.");
var filenames = Driver(
    new TestInput("one/editor.xdlt", """<dictionary name="a-b" language="en" namespace="One"><item name="x">a</item></dictionary>"""),
    new TestInput("two/editor.xdlt", """<dictionary name="a.b" language="en" namespace="Two"><item name="x">b</item></dictionary>"""),
    new TestInput("three/editor.xdlt", """<dictionary name="a b" language="en" namespace="Three"><item name="x">c</item></dictionary>"""))
    .RunGeneratorsAndUpdateCompilation(compilation, out var filenamesOutput, out var filenameDiagnostics);
Require(filenameDiagnostics.Length == 0 && filenames.GetRunResult().GeneratedTrees.Length == 3,
    "Same-named template files in separate namespaces collided: " + string.Join(", ", filenameDiagnostics));
Require(!filenamesOutput.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error),
    "Separate namespaces did not compile.");
Console.WriteLine("Localization generator checks passed, including generated-code compilation against the real engine.");

GeneratorDriverRunResult Run(string xml, string? translation = null, TestInput? extra = null)
{
    var inputs = new List<AdditionalText> { new TestInput("game.xdlt", xml) };

    if (translation != null)
        inputs.Add(new TestInput("de.xdl", translation));

    if (extra != null)
        inputs.Add(extra);

    var driver = Driver(inputs.ToArray()).RunGeneratorsAndUpdateCompilation(compilation, out var output, out var diagnostics);

    if (diagnostics.All(d => d.Severity != DiagnosticSeverity.Error))
        Require(!output.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error),
            string.Join(Environment.NewLine, output.GetDiagnostics()));

    return driver.GetRunResult();
}

void CheckDiagnostic(string xml, string expected, string? translation = null)
{
    var result = Run(xml, translation);
    Require(result.Diagnostics.Any(d => d.Id == expected), $"Expected {expected}: {string.Join(", ", result.Diagnostics)}");
    Require(result.Diagnostics.All(d => d.Id != "CS8785"), "Generator crashed instead of reporting an input diagnostic.");
}

static GeneratorDriver Driver(params AdditionalText[] inputs) =>
    CSharpGeneratorDriver.Create(new[] { new LocalizationGenerator().AsSourceGenerator() },
        inputs.ToImmutableArray(), CSharpParseOptions.Default);

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
