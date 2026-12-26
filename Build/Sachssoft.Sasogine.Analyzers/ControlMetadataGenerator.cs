using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml.Linq;

namespace Sachssoft.Sasogine.Analyzers;

/// <summary>Generates opt-in control and style metadata without runtime discovery.</summary>
[Generator(LanguageNames.CSharp)]
public sealed class ControlMetadataGenerator : IIncrementalGenerator
{
    /// <summary>Reports invalid editor hints.</summary>
    private static readonly DiagnosticDescriptor InvalidHints = new("SASCTRL002", "Invalid style property hints", "{0}", "Sasogine.Controls", DiagnosticSeverity.Error, true);

    /// <summary>Reports assembly names that cannot form the generated namespace.</summary>
    private static readonly DiagnosticDescriptor InvalidNamespace = new("SASCTRL003", "Invalid metadata namespace", "{0}", "Sasogine.Controls", DiagnosticSeverity.Error, true);

    /// <summary>Reports an explicitly annotated property without a unique style mapping.</summary>
    private static readonly DiagnosticDescriptor InvalidProperty = new("SASCTRL001", "Invalid style property metadata", "{0}", "Sasogine.Controls", DiagnosticSeverity.Error, true);

    /// <summary>Registers the incremental discovery pipeline.</summary>
    /// <param name="context">The generator initialization context.</param>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var classes = context.SyntaxProvider.CreateSyntaxProvider(
            static (node, _) => node is ClassDeclarationSyntax,
            static (syntax, token) => syntax.SemanticModel.GetDeclaredSymbol((ClassDeclarationSyntax)syntax.Node, token) as INamedTypeSymbol)
            .Where(static symbol => symbol is not null).Collect();
        context.RegisterSourceOutput(context.CompilationProvider.Combine(classes).Combine(context.AnalyzerConfigOptionsProvider),
            static (production, input) => Generate(production, input.Left.Left, input.Left.Right, input.Right));
    }

    /// <summary>Produces a single assembly-specific registration entry point.</summary>
    /// <param name="context">The production context.</param>
    /// <param name="compilation">The current compilation.</param>
    /// <param name="classes">The discovered class symbols.</param>
    /// <param name="options">The compiler-visible project settings for naming and source paths.</param>
    private static void Generate(SourceProductionContext context, Compilation compilation, ImmutableArray<INamedTypeSymbol?> classes,
        AnalyzerConfigOptionsProvider options)
    {
        var control = compilation.GetTypeByMetadataName("Sachssoft.Engine.Controls.Control");
        var styleProperty = compilation.GetTypeByMetadataName("Sachssoft.Engine.Controls.Styling.StyleProperty`1");
        var attribute = compilation.GetTypeByMetadataName("Sachssoft.Engine.Controls.Styling.StylePropertyAttribute");

        if (control is null || styleProperty is null || attribute is null)
            return;

        var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        INamedTypeSymbol[] controls = classes.OfType<INamedTypeSymbol>().OrderBy(static t => t.ToDisplayString(), StringComparer.Ordinal)
            .Where(type => seen.Add(type) && type.DeclaredAccessibility == Accessibility.Public && type.ContainingType is null &&
                !type.IsGenericType && DerivesFrom(type, control)).ToArray();
        bool native = SymbolEqualityComparer.Default.Equals(control.ContainingAssembly, compilation.Assembly);
        if (!native && controls.Length == 0)
            return;

        options.GlobalOptions.TryGetValue("build_property.ControlMetadataNamespace", out string? configuredNamespace);
        string assembly = compilation.AssemblyName ?? "Controls";
        if (!string.IsNullOrWhiteSpace(configuredNamespace))
        {
            if (!IsValidNamespace(configuredNamespace!))
            {
                context.ReportDiagnostic(Diagnostic.Create(InvalidNamespace, Location.None,
                    $"'{configuredNamespace}' is not a valid generated namespace. Set ControlMetadataNamespace to a dotted C# namespace without underscores."));
                return;
            }
            assembly = configuredNamespace!;
        }
        else if (!IsValidNamespace(assembly))
            assembly = "Sasogine.GeneratedAssemblies.Assembly" + string.Concat(Encoding.UTF8.GetBytes(assembly)
                .Select(value => value.ToString("X2", CultureInfo.InvariantCulture)));

        string generatedNamespace = assembly + ".Generated";
        options.GlobalOptions.TryGetValue("build_property.MSBuildProjectDirectory", out string? projectDirectory);
        var partialControls = new HashSet<INamedTypeSymbol>(controls.Where(type => CanExtend(compilation, type, context.CancellationToken)), SymbolEqualityComparer.Default);
        var hintNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var registration = new StringBuilder("// <auto-generated/>\n#nullable enable\n");
        if (native)
            registration.Append("global using SasogineMetadataRegistration = global::").Append(generatedNamespace).AppendLine(".ControlMetadataRegistration;");
        registration.Append("namespace ").Append(generatedNamespace).AppendLine(";")
            .AppendLine("/// <summary>Registers control metadata generated for this assembly.</summary>")
            .AppendLine("public static partial class ControlMetadataRegistration\n{")
            .AppendLine("    /// <summary>Registers the generated entries in an editor-owned registry.</summary>")
            .AppendLine("    /// <param name=\"registry\">The destination metadata registry.</param>")
            .AppendLine("    public static void Register(global::Sachssoft.Engine.Controls.Styling.ControlMetadataRegistry registry)\n    {");

        for (int i = 0; i < controls.Length; i++)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            INamedTypeSymbol type = controls[i];
            string typeName = TypeName(type);
            string baseName = SymbolEqualityComparer.Default.Equals(type, control) ? "null" : "typeof(" + TypeName(type.BaseType!) + ")";
            bool extend = partialControls.Contains(type);
            string method = extend ? "RegisterProperties" : "RegisterControl" + i.ToString(CultureInfo.InvariantCulture);
            var code = new StringBuilder("// <auto-generated/>\n#nullable enable\n");
            if (extend)
            {
                if (!type.ContainingNamespace.IsGlobalNamespace)
                    code.Append("namespace ").Append(type.ContainingNamespace.ToDisplayString()).AppendLine(";");
                code.Append("public partial class ").Append(EscapeIdentifier(type.Name)).AppendLine("\n{");
                registration.Append("        ").Append(typeName).Append('.').Append(method).AppendLine("(registry);");
            }
            else
            {
                code.Append("namespace ").Append(generatedNamespace).AppendLine(";")
                    .AppendLine("public static partial class ControlMetadataRegistration\n{");
                registration.Append("        ").Append(method).AppendLine("(registry);");
            }

            code.AppendLine("    /// <summary>Registers the directly declared style properties and control metadata.</summary>")
                .AppendLine("    /// <param name=\"registry\">The destination metadata registry.</param>")
                .Append(extend ? "    internal static " : "    private static ");
            if (extend && HasGeneratedBase(type, partialControls))
                code.Append("new ");
            code.Append("void ").Append(method).AppendLine("(global::Sachssoft.Engine.Controls.Styling.ControlMetadataRegistry registry)\n    {")
                .Append("        registry.Register(new global::Sachssoft.Engine.Controls.Styling.ControlMetadata(typeof(")
                .Append(typeName).Append("), ").Append(baseName)
                .AppendLine(", new global::Sachssoft.Engine.Controls.Styling.ControlPropertyMetadata[]\n        {");

            var keys = StyleKeys(compilation, type, styleProperty, context.CancellationToken);
            foreach (var property in type.GetMembers().OfType<IPropertySymbol>().OrderBy(static p => p.Name, StringComparer.Ordinal))
            {
                var hints = property.GetAttributes().FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, attribute));
                bool hasKey = keys.TryGetValue(property.Name, out var key);
                var field = hasKey ? FindField(compilation, property, styleProperty, key.Field, context.CancellationToken) : null;
                if (field is null)
                {
                    if (hints is not null)
                        context.ReportDiagnostic(Diagnostic.Create(InvalidProperty, property.Locations.FirstOrDefault(),
                            $"'{property.Name}' must map uniquely to a StyleProperty<T> field and an ApplyStyle key."));

                    continue;
                }

                AppendProperty(context, compilation, code, property, field, key.Converter, hints);
            }

            bool factory = !type.IsAbstract && type.InstanceConstructors.Any(static c =>
                c.DeclaredAccessibility == Accessibility.Public && c.Parameters.Length == 0) &&
                !type.GetMembers().Any(static m => m is IPropertySymbol p && p.IsRequired || m is IFieldSymbol f && f.IsRequired);
            code.Append("        }");
            if (factory)
                code.Append(", static () => new ").Append(typeName).Append("()");

            code.AppendLine("));").AppendLine("    }\n}");
            string hint = PropertyHint(type, projectDirectory, context.CancellationToken);
            if (!hintNames.Add(hint))
            {
                hint = typeName.Replace("global::", "").Replace('.', '/') + ".properties.g.cs";
                if (!hintNames.Add(hint))
                    hint = i.ToString(CultureInfo.InvariantCulture) + "/" + hint;
            }
            context.AddSource(hint, SourceText.From(code.ToString(), Encoding.UTF8));
        }

        registration.AppendLine("    }\n}");
        context.AddSource("ControlMetadataRegistration.g.cs", SourceText.From(registration.ToString(), Encoding.UTF8));
    }

    /// <summary>Checks whether a name can form a dotted generated namespace without underscores.</summary>
    /// <param name="name">The candidate namespace.</param>
    /// <returns>True when all segments are valid identifiers.</returns>
    private static bool IsValidNamespace(string name) =>
        name.Split('.').All(part => SyntaxFacts.IsValidIdentifier(part) && !part.Contains("_"));

    /// <summary>Checks whether a control can receive its own generated partial registration method.</summary>
    /// <param name="compilation">The current compilation.</param>
    /// <param name="type">The declaring control.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>True when all declarations are partial and the method name is available.</returns>
    private static bool CanExtend(Compilation compilation, INamedTypeSymbol type, CancellationToken token)
    {
        if (type.GetMembers("RegisterProperties").Length != 0 ||
            !type.DeclaringSyntaxReferences.All(reference => reference.GetSyntax(token) is ClassDeclarationSyntax declaration &&
                declaration.Modifiers.Any(SyntaxKind.PartialKeyword)))
            return false;

        for (INamedTypeSymbol? parent = type.BaseType; parent is not null; parent = parent.BaseType)
            if (parent.GetMembers("RegisterProperties").Any(member => compilation.IsSymbolAccessibleWithin(member, type)))
                return false;
        return true;
    }

    /// <summary>Detects inherited registration methods emitted in the same compilation.</summary>
    /// <param name="type">The declaring control.</param>
    /// <param name="partialControls">Controls receiving generated partial methods.</param>
    /// <returns>True when the generated method must explicitly hide an inherited method.</returns>
    private static bool HasGeneratedBase(INamedTypeSymbol type, HashSet<INamedTypeSymbol> partialControls)
    {
        for (INamedTypeSymbol? parent = type.BaseType; parent is not null; parent = parent.BaseType)
            if (partialControls.Contains(parent))
                return true;
        return false;
    }

    /// <summary>Preserves the declaring source folder for generated IDE nesting.</summary>
    /// <param name="type">The declaring control.</param>
    /// <param name="projectDirectory">The optional compiler-visible project directory.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The relative generated source hint.</returns>
    private static string PropertyHint(INamedTypeSymbol type, string? projectDirectory, CancellationToken token)
    {
        string filename = type.Name + ".properties.g.cs";
        if (string.IsNullOrEmpty(projectDirectory))
            return filename;

        string root = projectDirectory!.Replace('\\', '/').TrimEnd('/') + "/";
        string path = type.DeclaringSyntaxReferences.First().GetSyntax(token).SyntaxTree.FilePath.Replace('\\', '/');
        if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            return filename;

        string relative = path.Substring(root.Length);
        int separator = relative.LastIndexOf('/');
        return separator < 0 ? filename : relative.Substring(0, separator + 1) + filename;
    }

    /// <summary>Escapes a C# keyword used as an identifier.</summary>
    /// <param name="name">The source identifier.</param>
    /// <returns>A valid declaration name.</returns>
    private static string EscapeIdentifier(string name) =>
        SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None ? "@" + name : name;

    /// <summary>Checks inheritance without inspecting runtime types.</summary>
    /// <param name="type">The candidate type.</param>
    /// <param name="control">The root control symbol.</param>
    /// <returns>Whether the candidate is a control.</returns>
    private static bool DerivesFrom(INamedTypeSymbol type, INamedTypeSymbol control)
    {
        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
            if (SymbolEqualityComparer.Default.Equals(current, control))
                return true;

        return false;
    }

    /// <summary>Finds explicit style keys, converter names and uniquely applied style fields in ApplyStyle.</summary>
    /// <param name="compilation">The current compilation.</param>
    /// <param name="type">The declaring control.</param>
    /// <param name="styleProperty">The generic style field definition.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The recognized keys with converter names and unambiguous applied fields.</returns>
    private static Dictionary<string, (string? Converter, IFieldSymbol? Field)> StyleKeys(Compilation compilation,
        INamedTypeSymbol type, INamedTypeSymbol styleProperty, CancellationToken token)
    {
        var keys = new Dictionary<string, (string? Converter, IFieldSymbol? Field)>(StringComparer.Ordinal);
        foreach (var method in type.GetMembers("ApplyStyle").OfType<IMethodSymbol>())
        foreach (var reference in method.DeclaringSyntaxReferences)
        {
            var syntax = reference.GetSyntax(token);
            var model = compilation.GetSemanticModel(syntax.SyntaxTree);
            foreach (var section in syntax.DescendantNodes().OfType<SwitchSectionSyntax>())
            {
                var details = ReadStyleApplication(section, model, styleProperty, token);
                foreach (var label in section.Labels.OfType<CaseSwitchLabelSyntax>())
                {
                    var constant = model.GetConstantValue(label.Value, token);
                    if (constant.HasValue && constant.Value is string key)
                        keys[key] = details;
                }
            }

            // Single-property controls may read style.Values directly without iterating a switch.
            foreach (var conditional in syntax.DescendantNodes().OfType<IfStatementSyntax>())
            foreach (var lookup in conditional.Condition.DescendantNodesAndSelf().OfType<InvocationExpressionSyntax>())
            {
                if (lookup.Expression is not MemberAccessExpressionSyntax access ||
                    model.GetSymbolInfo(lookup, token).Symbol is not IMethodSymbol { Name: "TryGetValue" } ||
                    model.GetSymbolInfo(access.Expression, token).Symbol is not IPropertySymbol { Name: "Values" } values ||
                    values.ContainingType.Name != "Style" || lookup.ArgumentList.Arguments.Count == 0)
                    continue;

                var constant = model.GetConstantValue(lookup.ArgumentList.Arguments[0].Expression, token);
                var details = ReadStyleApplication(conditional, model, styleProperty, token);
                if (constant.HasValue && constant.Value is string key && details.Field is not null)
                    keys[key] = details;
            }
        }

        return keys;
    }

    /// <summary>Reads converter and uniquely applied field information from a style application branch.</summary>
    /// <param name="syntax">The switch section or conditional containing the style application.</param>
    /// <param name="model">The semantic model supplying resolved symbols.</param>
    /// <param name="styleProperty">The generic style field definition.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The converter and unambiguously applied field, when available.</returns>
    private static (string? Converter, IFieldSymbol? Field) ReadStyleApplication(SyntaxNode syntax, SemanticModel model,
        INamedTypeSymbol styleProperty, CancellationToken token)
    {
        string? converter = null;
        var appliedFields = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        foreach (var invocation in syntax.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (model.GetSymbolInfo(invocation, token).Symbol is not IMethodSymbol symbol)
                continue;

            if (symbol.Name == "Apply" && SymbolEqualityComparer.Default.Equals(symbol.ContainingType.OriginalDefinition, styleProperty) &&
                model.GetOperation(invocation, token) is IInvocationOperation { Instance: IFieldReferenceOperation applied })
                appliedFields.Add(applied.Field);

            if (converter is null && symbol.Name == "Convert" && symbol.ContainingType.Name == "ValueConverterRegistry" &&
                invocation.ArgumentList.Arguments.Count > 0)
            {
                var constant = model.GetConstantValue(invocation.ArgumentList.Arguments[0].Expression, token);
                if (constant.HasValue && constant.Value is string value)
                    converter = value;
            }
        }

        return (converter, appliedFields.Count == 1 ? (IFieldSymbol)appliedFields.Single() : null);
    }

    /// <summary>Resolves the style field from property symbol references and the field applied by its matching style key.</summary>
    /// <param name="compilation">The current compilation.</param>
    /// <param name="property">The candidate property.</param>
    /// <param name="styleProperty">The generic style field definition.</param>
    /// <param name="appliedField">The unique field applied by this property's style key, if available.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The unique field, or null if the mapping is ambiguous.</returns>
    private static IFieldSymbol? FindField(Compilation compilation, IPropertySymbol property, INamedTypeSymbol styleProperty,
        IFieldSymbol? appliedField, CancellationToken token)
    {
        if (property.IsStatic || property.DeclaredAccessibility != Accessibility.Public || property.GetMethod is null)
            return null;

        var fields = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        var visited = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
        VisitGetter(compilation, property, property, styleProperty, fields, visited, token);
        if (fields.Count == 1)
            return (IFieldSymbol)fields.Single();

        if (appliedField is null)
            return null;

        if (fields.Contains(appliedField))
            return appliedField;

        // A computed effective getter can expose a resolved value while its setter still assigns the exact style field.
        // Require both an unambiguous ApplyStyle field and a direct setter symbol reference.
        if (fields.Count == 0 && property.SetMethod is not null &&
            appliedField.Type is INamedTypeSymbol named &&
            (SymbolEqualityComparer.Default.Equals(named.TypeArguments[0], property.Type) ||
                named.TypeArguments[0] is INamedTypeSymbol optional &&
                optional.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
                SymbolEqualityComparer.Default.Equals(optional.TypeArguments[0], property.Type)))
        {
            foreach (var reference in property.SetMethod.DeclaringSyntaxReferences)
            {
                var syntax = reference.GetSyntax(token);
                var model = compilation.GetSemanticModel(syntax.SyntaxTree);
                if (syntax.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Any(name =>
                    SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(name, token).Symbol, appliedField)))
                    return appliedField;
            }
        }

        return null;
    }

    /// <summary>Follows same-type forwarding getters to their actual style field.</summary>
    /// <param name="compilation">The current compilation.</param>
    /// <param name="root">The public property being registered.</param>
    /// <param name="current">The getter being examined.</param>
    /// <param name="styleProperty">The generic style field definition.</param>
    /// <param name="fields">The discovered style fields.</param>
    /// <param name="visited">The visited properties, guarding cycles.</param>
    /// <param name="token">The cancellation token.</param>
    private static void VisitGetter(Compilation compilation, IPropertySymbol root, IPropertySymbol current,
        INamedTypeSymbol styleProperty, HashSet<ISymbol> fields, HashSet<ISymbol> visited, CancellationToken token)
    {
        if (!visited.Add(current) || current.GetMethod is null)
            return;

        foreach (var reference in current.GetMethod.DeclaringSyntaxReferences)
        {
            var syntax = reference.GetSyntax(token);
            var model = compilation.GetSemanticModel(syntax.SyntaxTree);
            foreach (var name in syntax.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>())
            {
                var symbol = model.GetSymbolInfo(name, token).Symbol;
                if (symbol is IFieldSymbol field &&
                    field.Type is INamedTypeSymbol named && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, styleProperty) &&
                    (SymbolEqualityComparer.Default.Equals(named.TypeArguments[0], root.Type) ||
                        named.TypeArguments[0] is INamedTypeSymbol optional &&
                        optional.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T &&
                        SymbolEqualityComparer.Default.Equals(optional.TypeArguments[0], root.Type)))
                    fields.Add(field);
                else if (symbol is IPropertySymbol forwarding &&
                    SymbolEqualityComparer.Default.Equals(forwarding.ContainingType, root.ContainingType))
                    VisitGetter(compilation, root, forwarding, styleProperty, fields, visited, token);
            }
        }
    }

    /// <summary>Writes one metadata initializer using only safely representable values.</summary>
    /// <param name="context">The production context.</param>
    /// <param name="compilation">The current compilation.</param>
    /// <param name="code">The source builder.</param>
    /// <param name="property">The public property.</param>
    /// <param name="field">The associated style field.</param>
    /// <param name="converter">The explicit converter identifier.</param>
    /// <param name="hints">Optional attribute values.</param>
    private static void AppendProperty(SourceProductionContext context, Compilation compilation, StringBuilder code,
        IPropertySymbol property, IFieldSymbol field, string? converter, AttributeData? hints)
    {
        var attributes = hints?.NamedArguments.ToDictionary(static p => p.Key, static p => p.Value, StringComparer.Ordinal) ??
            new Dictionary<string, TypedConstant>(StringComparer.Ordinal);
        if (!ValidHints(attributes))
        {
            context.ReportDiagnostic(Diagnostic.Create(InvalidHints, property.Locations.FirstOrDefault(), $"'{property.Name}' has invalid Min, Max, Step or Precision values."));
            return;
        }

        bool nullable = property.NullableAnnotation == NullableAnnotation.Annotated ||
            property.Type is INamedTypeSymbol n && n.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
        string? defaultValue = null;
        if (attributes.TryGetValue("DefaultValue", out var explicitDefault))
        {
            if (explicitDefault.Kind != TypedConstantKind.Array && explicitDefault.Kind != TypedConstantKind.Type)
                defaultValue = Literal(explicitDefault.Value, explicitDefault.Type);

            bool compatible = defaultValue == "null" ? nullable : explicitDefault.Type is not null &&
                compilation is CSharpCompilation csharp && csharp.ClassifyConversion(explicitDefault.Type, property.Type).IsImplicit;

            if (defaultValue is null || !compatible)
            {
                context.ReportDiagnostic(Diagnostic.Create(InvalidHints, property.Locations.FirstOrDefault(),
                    $"'{property.Name}' has a DefaultValue incompatible with its property type."));
                return;
            }
        }
        else
        {
            foreach (var reference in field.DeclaringSyntaxReferences)
            {
                if (reference.GetSyntax(context.CancellationToken) is not VariableDeclaratorSyntax variable || variable.Initializer is null)
                    continue;

                var model = compilation.GetSemanticModel(variable.SyntaxTree);
                if (model.GetOperation(variable.Initializer.Value, context.CancellationToken) is IObjectCreationOperation creation && creation.Arguments.Length == 1)
                    defaultValue = SafeValue(creation.Arguments[0].Value);
            }

            // A nullable storage sentinel does not declare the resolved default of a non-nullable public property.
            if (!nullable && defaultValue == "null")
                defaultValue = null;
        }

        var enumType = nullable && property.Type is INamedTypeSymbol nt && nt.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
            ? nt.TypeArguments[0] : property.Type;
        code.Append("            new(").Append(Quote(property.Name)).Append(", typeof(").Append(TypeName(property.Type))
            .Append("), ").Append(converter is null ? "null" : Quote(converter)).AppendLine(")\n            {");
        var generated = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["DisplayName"] = Quote(DisplayName(property.Name)),
            ["Description"] = Quote(Description(property, context.CancellationToken)),
            ["IsNullable"] = nullable ? "true" : "false",
            ["IsReadOnly"] = property.SetMethod?.DeclaredAccessibility == Accessibility.Public ? "false" : "true"
        };

        if (defaultValue is not null)
        {
            generated["HasDefaultValue"] = "true";
            generated["DefaultValue"] = defaultValue == "null" ? "null" : "(" + TypeName(property.Type) + ")(" + defaultValue + ")";
        }

        if (enumType.TypeKind == TypeKind.Enum)
            generated["EnumNames"] = "new string[] { " + string.Join(", ", enumType.GetMembers().OfType<IFieldSymbol>()
                .Where(static f => f.HasConstantValue).Select(static f => Quote(f.Name))) + " }";

        foreach (var pair in attributes)
            if (pair.Key != "DefaultValue" && pair.Value.Value is not null && Literal(pair.Value.Value, pair.Value.Type) is string literal)
                generated[pair.Key] = literal;

        foreach (var pair in generated.OrderBy(static p => p.Key, StringComparer.Ordinal))
            code.Append("                ").Append(pair.Key).Append(" = ").Append(pair.Value).AppendLine(",");

        code.AppendLine("            },");
    }

    /// <summary>Checks finite and ordered numeric editor hints.</summary>
    /// <param name="values">The explicitly provided attribute values.</param>
    /// <returns>Whether the hints are valid.</returns>
    private static bool ValidHints(Dictionary<string, TypedConstant> values)
    {
        double? min = values.TryGetValue("Min", out var low) ? (double?)low.Value : null;
        double? max = values.TryGetValue("Max", out var high) ? (double?)high.Value : null;
        double? step = values.TryGetValue("Step", out var increment) ? (double?)increment.Value : null;
        return (!min.HasValue || !double.IsNaN(min.Value) && !double.IsInfinity(min.Value)) &&
            (!max.HasValue || !double.IsNaN(max.Value) && !double.IsInfinity(max.Value)) &&
            (!min.HasValue || !max.HasValue || min.Value <= max.Value) &&
            (!step.HasValue || step.Value > 0 && !double.IsInfinity(step.Value)) &&
            (!values.TryGetValue("Precision", out var p) || p.Value is int precision && precision >= 0);
    }

    /// <summary>Emits constants, known value-type constructions and explicitly supported conversions.</summary>
    /// <param name="operation">The initializer operation.</param>
    /// <returns>A safe source expression or null for unknown fallbacks.</returns>
    private static string? SafeValue(IOperation operation)
    {
        if (operation.ConstantValue.HasValue)
            return Literal(operation.ConstantValue.Value, operation.Type);

        if (operation is IConversionOperation conversion)
            return SafeValue(conversion.Operand);

        if (operation is IInvocationOperation invocation)
        {
            var method = invocation.TargetMethod.ReducedFrom ?? invocation.TargetMethod;

            if (method.Name == "ToBrush" && method.IsExtensionMethod &&
                method.ContainingType.ToDisplayString() == "Sachssoft.Engine.Controls.Brushes.BrushExtensions" &&
                method.Parameters.Length == 1 &&
                method.Parameters[0].Type.ToDisplayString() == "Microsoft.Xna.Framework.Color")
            {
                var operand = invocation.Instance ?? invocation.Arguments.FirstOrDefault()?.Value;

                if (operand is not null && SafeValue(operand) is string color)
                    return TypeName(method.ContainingType) + ".ToBrush(" + color + ")";
            }
        }

        if (operation is IDefaultValueOperation && operation.Type is not null)
            return "default(" + TypeName(operation.Type) + ")";

        if (operation is IObjectCreationOperation creation && creation.Type is not null && KnownValueType(creation.Type) &&
            creation.Constructor?.DeclaredAccessibility == Accessibility.Public)
        {
            var args = creation.Arguments.Select(static a => SafeValue(a.Value)).ToArray();
            if (args.All(static a => a is not null))
                return "new " + TypeName(creation.Type) + "(" + string.Join(", ", args) + ")";
        }

        if (operation is IPropertyReferenceOperation property && property.Property.IsStatic &&
            property.Property.DeclaredAccessibility == Accessibility.Public && KnownValueType(property.Property.ContainingType))
            return TypeName(property.Property.ContainingType) + "." + property.Property.Name;

        if (operation is IFieldReferenceOperation field && field.Field.IsStatic && field.Field.IsReadOnly &&
            field.Field.DeclaredAccessibility == Accessibility.Public && KnownValueType(field.Field.ContainingType))
            return TypeName(field.Field.ContainingType) + "." + field.Field.Name;

        return null;
    }

    /// <summary>Restricts nonconstant fallbacks to known deterministic value types.</summary>
    /// <param name="type">The candidate value type.</param>
    /// <returns>Whether a simple public construction is supported.</returns>
    private static bool KnownValueType(ITypeSymbol type) => type.ToDisplayString() is
        "Sachssoft.Engine.Size2" or "Sachssoft.Engine.Insets2" or "Microsoft.Xna.Framework.Color" or
        "Microsoft.Xna.Framework.Vector2" or "System.DateOnly" or "System.TimeOnly" or "System.TimeSpan" or
        "Sachssoft.Engine.Controls.Layouts.GridLength";

    /// <summary>Formats a constant as a C# literal.</summary>
    /// <param name="value">The constant value.</param>
    /// <param name="type">The optional constant type.</param>
    /// <returns>A source expression or null when unsupported.</returns>
    private static string? Literal(object? value, ITypeSymbol? type)
    {
        if (value is null)
            return "null";
        if (type?.TypeKind == TypeKind.Enum)
            return "(" + TypeName(type) + ")" + Convert.ToString(value, CultureInfo.InvariantCulture);

        return value switch
        {
            string s => Quote(s),
            bool b => b ? "true" : "false",
            char c => Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(c, true),
            float f when float.IsNaN(f) => "float.NaN",
            float f when float.IsPositiveInfinity(f) => "float.PositiveInfinity",
            float f when float.IsNegativeInfinity(f) => "float.NegativeInfinity",
            float f => f.ToString("R", CultureInfo.InvariantCulture) + "f",
            double d when double.IsNaN(d) => "double.NaN",
            double d when double.IsPositiveInfinity(d) => "double.PositiveInfinity",
            double d when double.IsNegativeInfinity(d) => "double.NegativeInfinity",
            double d => d.ToString("R", CultureInfo.InvariantCulture) + "d",
            decimal m => m.ToString(CultureInfo.InvariantCulture) + "m",
            uint u => u.ToString(CultureInfo.InvariantCulture) + "u",
            ulong ul => ul.ToString(CultureInfo.InvariantCulture) + "ul",
            long l => l.ToString(CultureInfo.InvariantCulture) + "L",
            int or short or byte or sbyte or ushort => Convert.ToString(value, CultureInfo.InvariantCulture),
            _ => null
        };
    }

    /// <summary>Creates a conventional English editor name.</summary>
    /// <param name="name">The C# property name.</param>
    /// <returns>The formatted display name.</returns>
    private static string DisplayName(string name)
    {
        string result = Regex.Replace(name, "(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", " ");
        if (result.StartsWith("Is ", StringComparison.Ordinal))
            result = result.Substring(3);

        return Regex.Replace(result, @"\b(Min|Max)\b", static m => m.Value == "Min" ? "Minimum" : "Maximum");
    }

    /// <summary>Reads the English summary without duplicating documentation.</summary>
    /// <param name="property">The documented property.</param>
    /// <param name="token">The cancellation token.</param>
    /// <returns>The normalized summary, or an empty string.</returns>
    private static string Description(IPropertySymbol property, CancellationToken token)
    {
        string? xml = property.GetDocumentationCommentXml(cancellationToken: token);
        if (string.IsNullOrWhiteSpace(xml))
            return string.Empty;

        try
        {
            var summary = XElement.Parse(xml).Element("summary");
            return summary is null ? string.Empty : Regex.Replace(summary.Value.Trim(), @"\s+", " ");
        }
        catch (System.Xml.XmlException)
        {
            return string.Empty;
        }
    }

    /// <summary>Formats a type identity suitable for typeof and typed constants.</summary>
    /// <param name="type">The symbol to format.</param>
    /// <returns>The qualified type name.</returns>
    private static string TypeName(ITypeSymbol type) => type.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    /// <summary>Escapes a string for generated C#.</summary>
    /// <param name="text">The original string.</param>
    /// <returns>A quoted C# literal.</returns>
    private static string Quote(string text) => Microsoft.CodeAnalysis.CSharp.SymbolDisplay.FormatLiteral(text, true);
}
