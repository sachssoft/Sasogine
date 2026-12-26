using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Sachssoft.Engine.Controls;
using Sachssoft.Engine.Controls.Brushes;
using Sachssoft.Engine.Controls.Styling;
using Sachssoft.Sasogine.Analyzers;

var registry = new UIRegistry().Metadata;
var properties = registry.GetProperties(typeof(ToggleSwitch)).ToDictionary(p => p.Name);
Require(properties.ContainsKey(nameof(Control.Padding)), "Forwarded inherited property was not generated.");
Require(properties.ContainsKey(nameof(Control.FontSize)), "Inherited font property was not generated.");
Require(properties[nameof(ToggleSwitch.ThumbSize)].DefaultValue is float size && size == 24f, "Wrong thumb fallback.");
Require(properties[nameof(ToggleSwitch.ThumbSize)].Converter == "Single", "Wrong persisted converter.");
Require(properties[nameof(ToggleSwitch.ThumbSize)].Category == "Appearance", "Explicit category was lost.");
Require(properties[nameof(ToggleSwitch.Thumb)].HasDefaultValue, "Known brush fallback was not generated.");
Require(properties[nameof(Control.Width)].IsNullable, "Nullable style value was not detected.");
Require(registry.Find(typeof(ToggleSwitch))?.Factory?.Invoke() is ToggleSwitch, "Concrete factory was not generated.");
Require(registry.Find(typeof(Control))?.Factory is null, "Root control should not have a factory.");
Require(registry.Find(typeof(ToggleButtonBase))?.Factory is null, "The shared toggle base must remain abstract.");
Require(properties[nameof(ToggleButtonBase.IsChecked)].IsNullable, "The shared checked state must be nullable.");
Require(registry.GetProperties(typeof(RadioButton)).Any(p => p.Name == nameof(SelectorButton.GroupName)), "RadioButton must inherit selector metadata.");
Require(!registry.GetProperties(typeof(RadioButton)).Any(p => p.Name == nameof(ToggleButton.IsThreeState)), "RadioButton must not inherit three-state activation.");

var rangeProperties = registry.GetProperties(typeof(Slider)).ToDictionary(p => p.Name);
Require(rangeProperties[nameof(RangeControl.Value)].DefaultValue is float rangeValue && rangeValue == 0f,
    "The clamped range getter did not resolve its own style field.");
Require(rangeProperties[nameof(OrientedRangeControl.Orientation)].DefaultValue is Sachssoft.Engine.Orientation rangeOrientation &&
    rangeOrientation == Sachssoft.Engine.Orientation.Horizontal, "Range orientation metadata is missing or incorrect.");
Require(!rangeProperties.ContainsKey("Axis"), "The obsolete range axis key was registered.");
Require(!registry.GetProperties(typeof(ValueBar)).Any(p => p.Name == nameof(OrientedRangeControl.Orientation)),
    "ValueBar must not expose orientation metadata.");
Require(registry.Find(typeof(OrientedRangeControl))?.Factory is null, "The oriented range base must remain abstract.");
Require(registry.GetProperties(typeof(ProgressBar)).Any(p => p.Name == nameof(OrientedRangeControl.Orientation)) &&
    registry.GetProperties(typeof(ScrollBar)).Any(p => p.Name == nameof(OrientedRangeControl.Orientation)),
    "ProgressBar and ScrollBar must retain orientation metadata.");
var wrapProperties = registry.GetProperties(typeof(Sachssoft.Engine.Controls.Layouts.WrapPanel)).ToDictionary(p => p.Name);
Require(wrapProperties.ContainsKey(nameof(OrientedRangeControl.Orientation)) && !wrapProperties.ContainsKey("Axis"),
    "WrapPanel must register only the unified orientation key.");

var textAlignment = registry.GetProperties(typeof(TextBox)).Single(p => p.Name == nameof(TextBox.TextVerticalAlignment));
Require(!textAlignment.IsNullable && !textAlignment.HasDefaultValue && textAlignment.Converter == "LayoutAlignment",
    "The contextual text alignment must be registered without a fixed or nullable default.");

var spinnerProperties = registry.GetProperties(typeof(NumericSpinner)).ToDictionary(p => p.Name);
foreach (string name in new[] { nameof(NumericSpinner.Minimum), nameof(NumericSpinner.Maximum),
    nameof(NumericSpinner.Value), nameof(NumericSpinner.Increment) })
{
    Require(spinnerProperties[name].Converter == "Decimal", "Spinner numeric metadata must use the decimal converter.");
    Require(!spinnerProperties.ContainsKey("Numeric" + name), "The obsolete numeric prefix was registered.");
}

var tableHeader = registry.GetProperties(typeof(DataTable)).Single(p => p.Name == nameof(DataTable.HeaderHeight));
Require(tableHeader.DefaultValue is float tableHeight && tableHeight == 38f && tableHeader.Converter == "Single",
    "The configured table header height must be editable.");
var statusLength = registry.GetProperties(typeof(StatusStrip)).Single(p => p.Name == nameof(StatusStrip.Length));
Require(statusLength.Converter == "GridLength" && statusLength.HasDefaultValue,
    "Direct style lookup must register the status-strip length.");
var inspectorWidth = registry.GetProperties(typeof(Sachssoft.Engine.Controls.Inspection.InspectorView))
    .Single(p => p.Name == "LabelInlineMinWidth");
Require(inspectorWidth.Converter == "Single" && !inspectorWidth.IsNullable && !inspectorWidth.HasDefaultValue,
    "A computed effective getter must resolve its directly assigned style field without inventing a default.");
Require(registry.GetProperties(typeof(Control)).Any(p => p.Name == nameof(Control.Font)) &&
    registry.GetProperties(typeof(Control)).Any(p => p.Name == nameof(Control.ToolTipContent)),
    "Font and tooltip content must be registered.");

const string nativeManifest = """
<UiSkin name="MetadataTest" atlas="metadata.atlas.xml">
  <Palette><Color name="Accent" value="#81AAE0" /></Palette>
  <Regions/>
  <Styles>
    <Style key="ToggleSwitch">
      <Value property="TrackSize" value="60,32"/>
      <Value property="ThumbSize" value="20"/>
      <Value property="Thumb" value="{Color Accent}"/>
      <Value property="Opacity" value="0.6"/>
      <Value property="ContentPadding" value="4"/>
      <Value property="CustomExtension" value="{CustomResource myValue}"/>
    </Style>
  </Styles>
</UiSkin>
""";
const string nativeAtlas = """
<TextureAtlas imagePath="metadata.png" width="1" height="1" />
""";
using var manifestStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(nativeManifest));
using var atlasStream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(nativeAtlas));
using var skin = ControlSkin.Read(manifestStream, atlasStream);
var nativeRegistry = new UIRegistry();
skin.Apply(nativeRegistry);
var authored = nativeRegistry.Styles["ToggleSwitch"];
var nativeSwitch = (ToggleSwitch)nativeRegistry.Create("ToggleSwitch");
nativeSwitch.ApplyStyle(authored);
Require(nativeSwitch.ThumbSize == 20f && nativeSwitch.TrackSize.Width == 60 &&
    nativeSwitch.Opacity == 0.6f && nativeSwitch.Thumb.ToColor().R == 129, "Registered native values were filtered out.");
Require(nativeSwitch.Padding.Equals(new Sachssoft.Engine.Insets2(4)), "Legacy property alias was not normalized.");
Require(Equals(authored.Values["CustomExtension"], "{CustomResource myValue}"), "Unknown custom reference was not preserved.");

var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
    .Concat(new[] { typeof(Control).Assembly.Location, typeof(Sachssoft.Engine.Size2).Assembly.Location,
        typeof(Microsoft.Xna.Framework.Color).Assembly.Location })
    .Distinct(StringComparer.OrdinalIgnoreCase).Select(path => MetadataReference.CreateFromFile(path));
const string source = """
using Sachssoft.Engine.Controls;
using Sachssoft.Engine.Controls.Brushes;
using Sachssoft.Engine.Controls.Styling;
public class CustomControl : Control
{
    private StyleProperty<float> _size = new(0f);
    internal float ConfigSize => _size.Value;
    /// <summary>Gets the custom size.</summary>
    [StyleProperty(Min = 0, Max = 100, Step = 0.5, Category = "Layout", DefaultValue = 0f)]
    public float CustomSize
    {
        get => ConfigSize;
        set => _size.SetLocal(value);
    }
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(CustomSize):
                    _size.Apply(Converters.Convert<float>("Single", entry.Value));
                    break;
            }
        }
    }
}
""";
var compilation = CSharpCompilation.Create("Custom.Metadata", new[] { CSharpSyntaxTree.ParseText(source) }, references,
    new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
var driver = CSharpGeneratorDriver.Create(new ControlMetadataGenerator().AsSourceGenerator()).RunGeneratorsAndUpdateCompilation(compilation,
    out var output, out var diagnostics);
Require(!diagnostics.Any(d => d.Severity == DiagnosticSeverity.Error), string.Join(Environment.NewLine, diagnostics));
Require(!output.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error), string.Join(Environment.NewLine, output.GetDiagnostics()));
var generatedSources = driver.GetRunResult().Results.Single().GeneratedSources;
string registration = generatedSources.Single(s => s.HintName == "ControlMetadataRegistration.g.cs").SourceText.ToString();
string generated = generatedSources.Single(s => s.HintName == "CustomControl.properties.g.cs").SourceText.ToString();
Require(registration.Contains("namespace Custom.Metadata.Generated;") &&
    generated.Contains("Min = 0d") && generated.Contains("HasDefaultValue = true") &&
    generated.Contains("Custom Size"), "Custom generated metadata is incomplete.");

var partialCompilation = compilation.RemoveAllSyntaxTrees().AddSyntaxTrees(CSharpSyntaxTree.ParseText(
    source.Replace("public class CustomControl", "public partial class CustomControl")));
var partialDriver = CSharpGeneratorDriver.Create(new ControlMetadataGenerator().AsSourceGenerator())
    .RunGeneratorsAndUpdateCompilation(partialCompilation, out var partialOutput, out var partialDiagnostics);
Require(!partialDiagnostics.Any(d => d.Severity == DiagnosticSeverity.Error) &&
    !partialOutput.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error), "Partial control registration did not compile.");
var partialSources = partialDriver.GetRunResult().Results.Single().GeneratedSources;
Require(partialSources.Single(s => s.HintName == "CustomControl.properties.g.cs").SourceText.ToString().Contains("partial class CustomControl") &&
    partialSources.Single(s => s.HintName == "ControlMetadataRegistration.g.cs").SourceText.ToString().Contains("CustomControl.RegisterProperties(registry)"),
    "Partial control registration was not generated separately.");
var invalid = compilation.RemoveAllSyntaxTrees().AddSyntaxTrees(CSharpSyntaxTree.ParseText(source.Replace("Max = 100", "Max = -1")));
var invalidRun = CSharpGeneratorDriver.Create(new ControlMetadataGenerator().AsSourceGenerator()).RunGenerators(invalid).GetRunResult();
Require(invalidRun.Diagnostics.Any(d => d.Id == "SASCTRL002"), "Invalid bounds did not report a diagnostic.");
var withoutAttribute = compilation.RemoveAllSyntaxTrees().AddSyntaxTrees(CSharpSyntaxTree.ParseText(
    source.Replace("[StyleProperty(Min = 0, Max = 100, Step = 0.5, Category = \"Layout\", DefaultValue = 0f)]", "")));
var optionalRun = CSharpGeneratorDriver.Create(new ControlMetadataGenerator().AsSourceGenerator()).RunGenerators(withoutAttribute).GetRunResult();
Require(optionalRun.Results.Single().GeneratedSources.Single(s => s.HintName == "CustomControl.properties.g.cs").SourceText.ToString().Contains("CustomSize"),
    "Optional attribute was incorrectly required.");
Console.WriteLine($"Control metadata checks passed: {registry.Entries.Count()} controls, {registry.Entries.Sum(c => c.Properties.Count)} declared properties.");

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
