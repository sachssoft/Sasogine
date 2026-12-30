using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;
using System.Xml.Linq;

namespace Sachssoft.Sasogine.Analyzers;

/// <summary>Generates strongly typed Sasogine localization keys from XDLT dictionaries.</summary>
[Generator(LanguageNames.CSharp)]
public sealed class LocalizationGenerator : IIncrementalGenerator
{
    /// <summary>Reports multiple templates for the same dictionary.</summary>
    private static readonly DiagnosticDescriptor DuplicateDictionary = Error("SASLOC005", "Duplicate source dictionary", "More than one .xdlt declares dictionary '{0}'");

    /// <summary>Reports multiple declarations of the same key within a dictionary.</summary>
    private static readonly DiagnosticDescriptor DuplicateKey = Error("SASLOC003", "Duplicate localization key", "Dictionary '{0}' contains duplicate key '{1}'");

    /// <summary>Reports a generated type name that is already in use.</summary>
    private static readonly DiagnosticDescriptor GeneratedTypeCollision = Error("SASLOC008", "Generated type already exists", "Generated type '{0}' conflicts with an existing type");

    /// <summary>Reports generated members that would have the same identifier.</summary>
    private static readonly DiagnosticDescriptor IdentifierCollision = Error("SASLOC004", "Generated identifier collision", "'{0}' conflicts with another generated member in '{1}'");

    /// <summary>Reports invalid dictionary metadata or structure.</summary>
    private static readonly DiagnosticDescriptor InvalidDictionary = Error("SASLOC002", "Invalid localization dictionary", "{0}");

    /// <summary>Reports XML that cannot be read safely.</summary>
    private static readonly DiagnosticDescriptor InvalidXml = Error("SASLOC001", "Invalid localization XML", "{0}");

    /// <summary>Reports translation entries that conflict with their template.</summary>
    private static readonly DiagnosticDescriptor TranslationMismatch = Error("SASLOC007", "Invalid translation", "{0}");

    /// <summary>Reports an unresolved or ambiguous source alias.</summary>
    private static readonly DiagnosticDescriptor UnknownSource = Error("SASLOC006", "Invalid asset source", "{0}");

    /// <summary>Registers incremental localization generation with the Roslyn pipeline.</summary>
    /// <param name="context">The incremental generator initialization context.</param>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var inputs = context.AdditionalTextsProvider
            .Where(static file => file.Path.EndsWith(".xdlt", StringComparison.OrdinalIgnoreCase) ||
                file.Path.EndsWith(".xdl", StringComparison.OrdinalIgnoreCase))
            .Select(static (file, cancellationToken) => new LocalizationInput(file.Path, file.GetText(cancellationToken)))
            .Collect();

        var options = context.AnalyzerConfigOptionsProvider.Select(static (provider, _) =>
        {
            provider.GlobalOptions.TryGetValue("build_property.RootNamespace", out string? rootNamespace);
            return rootNamespace ?? string.Empty;
        });

        var state = inputs.Combine(context.CompilationProvider).Combine(options);
        context.RegisterSourceOutput(state, static (production, value) =>
            Execute(production, value.Left.Left, value.Left.Right, value.Right));
    }

    /// <summary>Runs validation and emits source for the localization inputs.</summary>
    /// <param name="context">The context used to emit source and report diagnostics.</param>
    /// <param name="inputs">The localization files from the consuming project.</param>
    /// <param name="compilation">The consumer compilation and its references.</param>
    /// <param name="rootNamespace">The configured default namespace.</param>
    private static void Execute(SourceProductionContext context, ImmutableArray<LocalizationInput> inputs,
        Compilation compilation, string rootNamespace)
    {
        var documents = new List<DictionaryDocument>();
        foreach (var input in inputs.OrderBy(static f => f.Path, StringComparer.Ordinal))
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            if (input.Text is null)
            {
                Report(context, InvalidXml, input, (XElement?)null, "Could not read the localization file.");
                continue;
            }

            DictionaryDocument? document = Parse(context, input);
            if (document is not null) documents.Add(document);
        }

        var templates = new Dictionary<string, DictionaryDocument>(StringComparer.Ordinal);
        var translations = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var doc in documents)
        {
            if (doc.IsTemplate)
            {
                if (templates.ContainsKey(doc.Name))
                    Report(context, DuplicateDictionary, doc.Input, doc.Root, doc.Name);
                else templates.Add(doc.Name, doc);
            }
            else if (!translations.Add(doc.Name + "\u0000" + doc.Language))
            {
                Report(context, TranslationMismatch, doc.Input, doc.Root,
                    $"Duplicate translation dictionary '{doc.Name}' for language '{doc.Language}'.");
            }
        }

        foreach (var doc in documents.Where(static x => !x.IsTemplate))
        {
            if (!templates.TryGetValue(doc.Name, out var template))
            {
                Report(context, TranslationMismatch, doc.Input, doc.Root,
                    $"Translation '{doc.Name}' requires a corresponding .xdlt template.");
                continue;
            }

            foreach (var pair in doc.Entries)
            {
                if (!template.Entries.TryGetValue(pair.Key, out var entry))
                    Report(context, TranslationMismatch, doc.Input, pair.Value.Element,
                        $"Key '{pair.Key}' is not declared in dictionary '{doc.Name}.xdlt'.");
                else if (entry.IsAsset != pair.Value.IsAsset)
                    Report(context, TranslationMismatch, doc.Input, pair.Value.Element,
                        $"Key '{pair.Key}' changes between <item> and <asset>.");
                else if (!entry.IsAsset && !HasMatchingPlaceholders(entry.Element.Value, pair.Value.Element.Value))
                    Report(context, TranslationMismatch, doc.Input, pair.Value.Element,
                        $"Key '{pair.Key}' must preserve the template's composite-format argument indices.");
            }
        }

        string defaultNamespace = NormalizeNamespace(rootNamespace, compilation.AssemblyName ?? "Sasogine");
        var sourceTypes = documents.Any(static document => document.Entries.Values.Any(static entry => entry.IsAsset))
            ? FindResourceSources(compilation, context.CancellationToken)
            : new List<SourceType>();
        var generatedTypeNames = new HashSet<string>(StringComparer.Ordinal);
        var generatedFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var template in templates.Values.OrderBy(static x => x.Name, StringComparer.Ordinal))
        {
            string ns = template.Namespace ?? defaultNamespace;
            string className = NameToIdentifier(template.Name) + "Keys";
            string metadataNamespace = string.Concat(SyntaxFactory.ParseName(ns).DescendantTokens().Select(static token => token.ValueText));
            string metadataName = metadataNamespace + "." + className;
            if (!generatedTypeNames.Add(metadataName) || compilation.GetTypeByMetadataName(metadataName) is not null)
            {
                Report(context, GeneratedTypeCollision, template.Input, template.Root, metadataName);
                continue;
            }

            var tree = new ClassNode(className);
            var keySet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool valid = ReadNodes(context, template, template.Root, tree, keySet, sourceTypes, className);
            if (!valid) continue;

            string idsName = NameToIdentifier(template.Name) + "Ids";
            string idsMetadataName = metadataNamespace + "." + idsName;
            if (!generatedTypeNames.Add(idsMetadataName) || compilation.GetTypeByMetadataName(idsMetadataName) is not null)
            {
                Report(context, GeneratedTypeCollision, template.Input, template.Root, idsMetadataName);
                continue;
            }

            var output = new StringBuilder(4096);
            output.AppendLine("// <auto-generated />");
            output.AppendLine("#nullable enable");
            output.Append("namespace ").Append(ns).AppendLine(";").AppendLine();
            AppendClass(output, tree, 0, true);
            output.AppendLine();
            if (!AppendIds(context, template, output, idsName))
                continue;

            var assetDocuments = documents.Where(doc => doc.Name == template.Name);
            var resolvedSources = new List<SourceType>();
            foreach (var doc in assetDocuments)
            foreach (var entry in doc.Entries.Values.Where(static entry => entry.IsAsset))
            {
                var source = ResolveResourceSource(context, doc, entry.Element, sourceTypes);
                if (source is not null) resolvedSources.Add(source);
            }
            if (resolvedSources.Count > 0)
            {
                string factoryName = metadataName + "ResourceSources";
                if (!generatedTypeNames.Add(factoryName) || compilation.GetTypeByMetadataName(factoryName) is not null)
                {
                    Report(context, GeneratedTypeCollision, template.Input, template.Root, factoryName);
                    continue;
                }

                AppendSourceFactory(output, className, resolvedSources, sourceTypes);
            }
            string hintName = Path.GetFileName(template.Input.Path) + ".g.cs";
            if (!generatedFileNames.Add(hintName))
            {
                hintName = generatedFileNames.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + "/" + className + "/" + hintName;
                generatedFileNames.Add(hintName);
            }

            context.AddSource(hintName, SourceText.From(output.ToString(), Encoding.UTF8));
        }
    }

    /// <summary>Reads a dictionary and validates its metadata and entries.</summary>
    /// <param name="context">The context that receives diagnostics.</param>
    /// <param name="input">The localization file to parse.</param>
    /// <returns>The parsed dictionary, or null when validation failed.</returns>
    private static DictionaryDocument? Parse(SourceProductionContext context, LocalizationInput input)
    {
        try
        {
            using var reader = XmlReader.Create(new StringReader(input.Text!.ToString()),
                new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null });
            XDocument xml = XDocument.Load(reader, LoadOptions.SetLineInfo | LoadOptions.PreserveWhitespace);
            XElement? root = xml.Root;
            if (root is null || root.Name != "dictionary")
            {
                Report(context, InvalidDictionary, input, root, "Root element must be <dictionary>.");
                return null;
            }

            string name = ((string?)root.Attribute("name") ?? "").Trim();
            string language = ((string?)root.Attribute("language") ?? "").Trim();
            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(language))
            {
                Report(context, InvalidDictionary, input, root, "Dictionary requires nonempty name and language attributes.");
                return null;
            }

            bool isTemplate = input.Path.EndsWith(".xdlt", StringComparison.OrdinalIgnoreCase);
            string? declaredNamespace = isTemplate ? ((string?)root.Attribute("namespace"))?.Trim() : null;
            if (declaredNamespace is not null && !declaredNamespace.Split('.').All(IsNamespaceIdentifier))
            {
                Report(context, InvalidDictionary, input, root,
                    $"The namespace '{declaredNamespace}' must be a dotted C# identifier.");
                return null;
            }

            var doc = new DictionaryDocument(input, root, name, language, isTemplate, declaredNamespace);
            bool valid = CollectEntries(context, doc, root);
            return valid ? doc : null;
        }
        catch (XmlException error)
        {
            Report(context, InvalidXml, input, error.LineNumber, error.Message);
            return null;
        }
        catch (Exception error) when (error is ArgumentException || error is InvalidOperationException)
        {
            Report(context, InvalidXml, input, (int?)null, error.Message);
            return null;
        }
    }

    /// <summary>Validates and indexes the leaves of a dictionary section.</summary>
    /// <param name="context">The context that receives diagnostics.</param>
    /// <param name="doc">The dictionary that receives validated entries.</param>
    /// <param name="container">The element containing the entries.</param>
    /// <returns>Whether all entries in the container are valid.</returns>
    private static bool CollectEntries(SourceProductionContext context, DictionaryDocument doc, XElement container)
    {
        bool valid = true;
        if (container.Nodes().OfType<XText>().Any(static text => !string.IsNullOrWhiteSpace(text.Value)))
        {
            Report(context, InvalidDictionary, doc.Input, container, $"Unexpected text in <{container.Name}>.");
            valid = false;
        }

        foreach (var child in container.Elements())
        {
            string kind = child.Name.ToString();
            if (kind == "section")
            {
                if (string.IsNullOrWhiteSpace((string?)child.Attribute("name")))
                {
                    Report(context, InvalidDictionary, doc.Input, child, "Section requires a name attribute.");
                    valid = false;
                }
                if (!CollectEntries(context, doc, child)) valid = false;
                continue;
            }
            if (kind != "item" && kind != "asset")
            {
                Report(context, InvalidDictionary, doc.Input, child,
                    $"Unsupported element <{kind}>. Expected <section>, <item> or <asset>.");
                valid = false;
                continue;
            }

            string key = ((string?)child.Attribute("name") ?? "").Trim();
            if (key.Length == 0 || key.Split('.').Any(string.IsNullOrWhiteSpace))
            {
                Report(context, InvalidDictionary, doc.Input, child, "Item or asset requires a name with nonempty key segments.");
                valid = false;
                continue;
            }
            if (child.HasElements)
            {
                Report(context, InvalidDictionary, doc.Input, child,
                    $"Key '{key}' must contain text, not child XML elements.");
                valid = false;
                continue;
            }

            if (doc.IsTemplate && kind == "item" && !HasMatchingPlaceholders(child.Value, child.Value))
            {
                Report(context, InvalidDictionary, doc.Input, child, $"Key '{key}' has an invalid composite-format item.");
                valid = false;
            }

            if (doc.Entries.ContainsKey(key))
            {
                Report(context, DuplicateKey, doc.Input, child, doc.Name, key);
                valid = false;
            }
            else doc.Entries.Add(key, new DictionaryEntry(child, kind == "asset"));
        }
        return valid;
    }

    /// <summary>Builds the typed key hierarchy for a dictionary section.</summary>
    /// <param name="context">The context that receives diagnostics.</param>
    /// <param name="document">The template containing the section.</param>
    /// <param name="container">The XML section or root element.</param>
    /// <param name="node">The generated class that receives the entries.</param>
    /// <param name="allKeys">The keys already encountered in the dictionary.</param>
    /// <param name="sourceTypes">The resource sources visible to the compilation.</param>
    /// <param name="className">The dictionary's root key class in the consuming assembly.</param>
    /// <returns>Whether the section could be generated.</returns>
    private static bool ReadNodes(SourceProductionContext context, DictionaryDocument document, XElement container,
        ClassNode node, HashSet<string> allKeys, List<SourceType> sourceTypes, string className)
    {
        bool valid = true;
        var memberNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (XElement child in container.Elements())
        {
            string kind = child.Name.LocalName;
            if (kind == "section")
            {
                string name = NameToIdentifier((string)child.Attribute("name")!);
                if (name == node.Name || !memberNames.Add(name))
                {
                    Report(context, IdentifierCollision, document.Input, child, name, node.Name);
                    valid = false;
                    continue;
                }
                var nested = new ClassNode(name);
                node.Classes.Add(nested);
                if (!ReadNodes(context, document, child, nested, allKeys, sourceTypes, className)) valid = false;
                continue;
            }
            if (kind != "item" && kind != "asset") continue;

            string key = ((string)child.Attribute("name")!).Trim();
            if (!allKeys.Add(key))
            {
                Report(context, DuplicateKey, document.Input, child, document.Name, key);
                valid = false;
                continue;
            }
            string member = NameToIdentifier(key);
            if (!memberNames.Add(member))
            {
                Report(context, IdentifierCollision, document.Input, child, member, node.Name);
                valid = false;
                continue;
            }
            if (member == node.Name)
            {
                Report(context, IdentifierCollision, document.Input, child, member, node.Name);
                valid = false;
                continue;
            }

            string value = kind == "item" ? child.Value : child.Value.Trim();
            string declaration;
            if (kind == "item")
            {
                declaration = "new(" + CSharpString(key) + ", " + CSharpString(value) + ")";
                node.Fields.Add(new GeneratedField(member, "global::Sachssoft.Engine.Resources.Localization.LocalizedTextEntry", declaration));
            }
            else
            {
                SourceType? source = ResolveResourceSource(context, document, child, sourceTypes);
                if (source is null)
                {
                    valid = false;
                    continue;
                }
                declaration = "new(" + CSharpString(key) + ", " + SourceConstruction(source, CSharpString(value), className) + ")";
                node.Fields.Add(new GeneratedField(member, "global::Sachssoft.Engine.Resources.Localization.LocalizedAssetEntry", declaration));
            }
        }
        return valid;
    }

    /// <summary>Compares argument indices in composite-format strings, allowing reordered or repeated arguments.</summary>
    /// <param name="template">The source text.</param>
    /// <param name="translation">The translated text.</param>
    /// <returns>Whether both texts preserve the same indices and their format items are well formed.</returns>
    private static bool HasMatchingPlaceholders(string template, string translation)
    {
        const string pattern = @"\{\{|\}\}|\{(?<index>[0-9]+) *(?:, *(?<alignment>-?[0-9]+) *)?(?::[^{}]*)?\}|(?<invalid>\{[0-9]?)|(?<invalid>\})";
        var source = new HashSet<int>();
        var target = new HashSet<int>();
        return Collect(template, source) && Collect(translation, target) && source.SetEquals(target);

        static bool Collect(string value, HashSet<int> indices)
        {
            bool strayBrace = false;
            foreach (Match match in Regex.Matches(value, pattern, RegexOptions.CultureInvariant))
            {
                if (match.Groups["invalid"] is { Success: true } invalid)
                {
                    if (invalid.Length > 1)
                        return false;

                    strayBrace = true;
                }

                if (match.Groups["alignment"] is { Success: true } alignment &&
                    (!int.TryParse(alignment.Value, out int width) || width is <= -1_000_000 or >= 1_000_000))
                {
                    return false;
                }

                if (match.Groups["index"] is { Success: true } index)
                {
                    if (!int.TryParse(index.Value, out int argument) || argument >= 1_000_000)
                        return false;

                    indices.Add(argument);
                }
            }

            return !strayBrace || indices.Count == 0;
        }
    }

    /// <summary>Resolves an asset element against the resource sources visible to the consumer.</summary>
    /// <param name="context">The generator context that receives diagnostics.</param>
    /// <param name="document">The dictionary containing the asset.</param>
    /// <param name="element">The asset declaration.</param>
    /// <param name="sourceTypes">The source aliases found in the compilation.</param>
    /// <returns>The unique source, or null if the declaration is invalid or ambiguous.</returns>
    private static SourceType? ResolveResourceSource(SourceProductionContext context, DictionaryDocument document,
        XElement element, List<SourceType> sourceTypes)
    {
        string sourceName = ((string?)element.Attribute("source") ?? "").Trim();
        string? provider = ((string?)(element.Attribute("provider") ?? element.Attribute("assembly")))?.Trim();
        if (element.Attribute("provider") is { } providerAttribute && element.Attribute("assembly") is { } assemblyAttribute &&
            !string.Equals(providerAttribute.Value.Trim(), assemblyAttribute.Value.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            Report(context, UnknownSource, document.Input, element, "The 'provider' and 'assembly' attributes disagree.");
            return null;
        }
        if (sourceName.Length == 0 || provider is { Length: 0 })
        {
            string message = sourceName.Length == 0
                ? "An asset requires a nonempty 'source' attribute."
                : "The 'provider' attribute must contain the provider's assembly name.";
            Report(context, UnknownSource, document.Input, element, message);
            return null;
        }

        var candidates = sourceTypes.Where(source => string.Equals(source.Name, sourceName, StringComparison.OrdinalIgnoreCase));
        var matches = candidates.Where(source => provider is null ||
            string.Equals(source.AssemblyName, provider, StringComparison.OrdinalIgnoreCase)).Take(2).ToArray();
        if (matches.Length == 1)
            return matches[0];

        string scope = provider is null ? "the referenced assemblies" : $"provider '{provider}'";
        string diagnostic = matches.Length == 0
            ? $"Asset source '{sourceName}' was not found in {scope}."
            : $"Asset source '{sourceName}' is ambiguous in {scope}.";
        if (provider is null || matches.Length == 0)
        {
            string availableProviders = string.Join(", ", candidates.Select(static source => source.AssemblyName)
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(static name => name, StringComparer.OrdinalIgnoreCase));
            if (availableProviders.Length > 0)
                diagnostic += $" Use 'provider' to select an assembly. Available providers: {availableProviders}.";
        }

        Report(context, UnknownSource, document.Input, element, diagnostic);
        return null;
    }

    /// <summary>Discovers candidate resource source constructors in the consumer and its references.</summary>
    /// <param name="compilation">The consumer compilation.</param>
    /// <param name="cancellationToken">The cancellation token for symbol enumeration.</param>
    /// <returns>The visible source aliases and implementations.</returns>
    private static List<SourceType> FindResourceSources(Compilation compilation, CancellationToken cancellationToken)
    {
        var result = new List<SourceType>();
        INamedTypeSymbol? resourceSource = compilation.GetTypeByMetadataName("Sachssoft.Engine.Resources.ResourceSourceBase");
        if (resourceSource is null || resourceSource.ContainingAssembly is not { } resourceAssembly)
            return result;

        INamedTypeSymbol? aliasAttribute = compilation.GetTypeByMetadataName("Sachssoft.Engine.Resources.ResourceSourceAttribute");
        INamedTypeSymbol? embeddedSource = resourceAssembly.GetTypeByMetadataName("Sachssoft.Engine.Resources.Sources.EmbeddedResourceSource");
        var assemblies = new HashSet<IAssemblySymbol>(SymbolEqualityComparer.Default) { resourceAssembly };
        bool discoveredAssembly;

        do
        {
            discoveredAssembly = false;

            foreach (IAssemblySymbol reference in compilation.SourceModule.ReferencedAssemblySymbols)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!assemblies.Contains(reference) &&
                    reference.Modules.Any(module => module.ReferencedAssemblySymbols.Any(assemblies.Contains)))
                {
                    discoveredAssembly |= assemblies.Add(reference);
                }
            }
        }
        while (discoveredAssembly);

        assemblies.Add(compilation.Assembly);

        foreach (IAssemblySymbol assembly in assemblies)
        foreach (INamedTypeSymbol type in EnumeratePublicTypes(assembly.GlobalNamespace, cancellationToken))
        {
            if (type.IsAbstract || !IsDerivedFrom(type, resourceSource) ||
                !type.InstanceConstructors.Any(static constructor => constructor.DeclaredAccessibility == Accessibility.Public &&
                    constructor.Parameters.Length == 1 && constructor.Parameters[0].RefKind == RefKind.None &&
                    constructor.Parameters[0].Type.SpecialType == SpecialType.System_String))
            {
                continue;
            }

            string typeName = type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
            bool useConsumerAssembly = SymbolEqualityComparer.Default.Equals(type, embeddedSource);
            const string suffix = "Source";
            if (useConsumerAssembly)
                result.Add(new SourceType("embedded", typeName, assembly.Name, useConsumerAssembly));

            if (type.Name.Length > suffix.Length && type.Name.EndsWith(suffix, StringComparison.Ordinal))
                result.Add(new SourceType(type.Name.Substring(0, type.Name.Length - suffix.Length), typeName, assembly.Name, useConsumerAssembly));

            if (aliasAttribute is null)
                continue;
            foreach (AttributeData attribute in type.GetAttributes())
            {
                if (SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, aliasAttribute) &&
                    attribute.ConstructorArguments.Length == 1 &&
                    attribute.ConstructorArguments[0].Value is string name && !string.IsNullOrWhiteSpace(name))
                {
                    result.Add(new SourceType(name, typeName, assembly.Name, useConsumerAssembly));
                }
            }
        }

        return result.GroupBy(static item => (item.Name.ToUpperInvariant(), item.AssemblyName.ToUpperInvariant(), item.TypeName))
            .Select(static group => group.First()).ToList();
    }

    /// <summary>Checks the base-type chain of a candidate resource source.</summary>
    /// <param name="type">The candidate type.</param>
    /// <param name="baseType">The required base type.</param>
    /// <returns>Whether the candidate derives from the required base type.</returns>
    private static bool IsDerivedFrom(INamedTypeSymbol type, INamedTypeSymbol baseType)
    {
        for (INamedTypeSymbol? current = type.BaseType; current is not null; current = current.BaseType)
            if (SymbolEqualityComparer.Default.Equals(current, baseType))
                return true;
        return false;
    }

    /// <summary>Enumerates public non-generic types available for generated constructor calls.</summary>
    /// <param name="owner">The namespace or type containing candidates.</param>
    /// <param name="cancellationToken">The cancellation token for enumeration.</param>
    /// <returns>The visible types and their eligible nested types.</returns>
    private static IEnumerable<INamedTypeSymbol> EnumeratePublicTypes(INamespaceOrTypeSymbol owner, CancellationToken cancellationToken)
    {
        foreach (INamedTypeSymbol type in owner.GetTypeMembers())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (type.DeclaredAccessibility != Accessibility.Public || type.Arity != 0)
                continue;

            yield return type;
            foreach (INamedTypeSymbol nested in EnumeratePublicTypes(type, cancellationToken))
                yield return nested;
        }

        if (owner is INamespaceSymbol ns)
        {
            foreach (INamespaceSymbol child in ns.GetNamespaceMembers())
            foreach (INamedTypeSymbol type in EnumeratePublicTypes(child, cancellationToken))
                yield return type;
        }
    }

    /// <summary>Emits constructor calls for resource sources selected by the dictionary and its translations.</summary>
    /// <param name="output">The generated source buffer.</param>
    /// <param name="className">The dictionary's generated key class name.</param>
    /// <param name="sources">The successfully resolved resource sources used by the dictionary.</param>
    /// <param name="availableSources">All visible sources used to detect ambiguous aliases.</param>
    private static void AppendSourceFactory(StringBuilder output, string className, List<SourceType> sources,
        List<SourceType> availableSources)
    {
        output.AppendLine();
        output.AppendLine("/// <summary>Resolves resource sources declared by this localization dictionary.</summary>");
        output.Append("public static class ").Append(className).AppendLine("ResourceSources");
        output.AppendLine("{");
        output.AppendLine("    /// <summary>Creates a resource source from its declared alias and provider.</summary>");
        output.AppendLine("    /// <param name=\"source\">The resource source alias.</param>");
        output.AppendLine("    /// <param name=\"provider\">The optional provider assembly name.</param>");
        output.AppendLine("    /// <param name=\"value\">The resource identifier.</param>");
        output.AppendLine("    /// <returns>The concrete resource source.</returns>");
        output.AppendLine("    /// <exception cref=\"global::System.InvalidOperationException\">The source is not registered.</exception>");
        output.AppendLine("    public static global::Sachssoft.Engine.Resources.ResourceSourceBase Resolve(string source, string? provider, string value)");
        output.AppendLine("    {");
        foreach (var item in sources.Distinct())
        {
            var matches = availableSources.Where(source => string.Equals(source.Name, item.Name, StringComparison.OrdinalIgnoreCase)).ToArray();
            bool providerIsUnique = matches.Count(source =>
                string.Equals(source.AssemblyName, item.AssemblyName, StringComparison.OrdinalIgnoreCase)) == 1;
            output.Append("        if (global::System.String.Equals(source, ").Append(CSharpString(item.Name))
                .Append(", global::System.StringComparison.OrdinalIgnoreCase) && (");
            if (matches.Length == 1)
                output.Append("provider is null || ");

            output.Append(providerIsUnique ? "global::System.String.Equals(provider, " + CSharpString(item.AssemblyName) +
                ", global::System.StringComparison.OrdinalIgnoreCase)" : "false")
                .AppendLine("))")
                .Append("            return ").Append(SourceConstruction(item, "value", className)).AppendLine(";");
        }
        output.AppendLine("        throw new global::System.InvalidOperationException($\"Unknown resource source '{source}' from '{provider}'.\");");
        output.AppendLine("    }");
        output.AppendLine("}");
    }

    /// <summary>Emits the constructor expression for a resource source.</summary>
    /// <param name="source">The resolved source implementation.</param>
    /// <param name="argument">The resource identifier as a C# expression.</param>
    /// <param name="className">A generated type locating the consumer assembly for embedded resources.</param>
    /// <returns>The constructor call for the resolved source.</returns>
    private static string SourceConstruction(SourceType source, string argument, string className)
    {
        string assemblyArgument = source.UseConsumerAssembly ? ", typeof(" + className + ").Assembly" : "";
        return "new " + source.TypeName + "(" + argument + assemblyArgument + ")";
    }

    /// <summary>Emits compile-time string constants using the dot-separated key hierarchy.</summary>
    /// <param name="context">The context reporting identifier conflicts.</param>
    /// <param name="document">The dictionary providing keys and source locations.</param>
    /// <param name="output">The generated source buffer.</param>
    /// <param name="className">The name of the constants class.</param>
    /// <returns>Whether each key could be represented without an identifier conflict.</returns>
    private static bool AppendIds(SourceProductionContext context, DictionaryDocument document, StringBuilder output, string className)
    {
        return WriteLevel(className, document.Entries.Keys.Select(key => (Key: key, Remaining: key)), 0);

        bool WriteLevel(string name, IEnumerable<(string Key, string Remaining)> entries, int depth)
        {
            string indent = new string(' ', depth * 4);
            output.Append(indent).AppendLine("/// <summary>Contains localization key identifiers.</summary>");
            output.Append(indent).Append("public static class ").AppendLine(name);
            output.Append(indent).AppendLine("{");
            var groups = entries.GroupBy(entry => entry.Remaining.Split('.')[0], StringComparer.Ordinal).ToArray();
            var names = new HashSet<string>(StringComparer.Ordinal) { name };
            foreach (var group in groups)
            {
                string member = group.Key.Length == 0 ? "Key" : NameToIdentifier(group.Key);
                if (!names.Add(member))
                {
                    Report(context, IdentifierCollision, document.Input, document.Entries[group.First().Key].Element, member, name);
                    return false;
                }

                if (group.Count() == 1 && group.First().Remaining == group.Key)
                {
                    output.Append(indent).AppendLine("    /// <summary>Identifies the localization entry.</summary>");
                    output.Append(indent).Append("    public const string ").Append(member).Append(" = ")
                        .Append(CSharpString(group.First().Key)).AppendLine(";");
                    continue;
                }

                if (!WriteLevel(member, group.Select(entry => (entry.Key,
                        entry.Remaining.Length == group.Key.Length ? "" : entry.Remaining.Substring(group.Key.Length + 1))), depth + 1))
                    return false;
            }

            output.Append(indent).AppendLine("}");
            return true;
        }
    }

    /// <summary>Emits a typed localization key class and its nested sections.</summary>
    /// <param name="output">The generated source buffer.</param>
    /// <param name="node">The class to emit.</param>
    /// <param name="depth">The nesting depth used for indentation.</param>
    /// <param name="root">Whether the class is the root dictionary class.</param>
    private static void AppendClass(StringBuilder output, ClassNode node, int depth, bool root)
    {
        string indent = new string(' ', depth * 4);
        output.Append(indent).Append("/// <summary>Contains ")
            .Append(root ? "the generated localization keys" : "localization keys")
            .AppendLine(" for this dictionary section.</summary>");
        output.Append(indent).Append("public static class ").Append(node.Name).AppendLine();
        output.Append(indent).AppendLine("{");
        foreach (var field in node.Fields)
        {
            output.Append(indent).Append("    /// <summary>Gets the localization entry for ")
                .Append(EscapeXml(field.Name)).AppendLine(".</summary>");
            output.Append(indent).Append("    public static readonly ").Append(field.Type)
                .Append(' ').Append(field.Name).Append(" = ").Append(field.Value).AppendLine(";");
        }
        foreach (var nested in node.Classes)
        {
            output.AppendLine();
            AppendClass(output, nested, depth + 1, false);
        }
        output.Append(indent).AppendLine("}");
    }

    /// <summary>Converts a dictionary name or key into a PascalCase identifier.</summary>
    /// <param name="value">The original dictionary name or key.</param>
    /// <returns>The generated C# identifier.</returns>
    private static string NameToIdentifier(string value)
    {
        var builder = new StringBuilder(value.Length + 1);
        bool upper = true;
        foreach (char character in value)
        {
            if (char.IsLetterOrDigit(character) || character == '_')
            {
                if (builder.Length == 0 && char.IsDigit(character)) builder.Append('_');
                builder.Append(upper ? char.ToUpperInvariant(character) : character);
                upper = false;
            }
            else upper = true;
        }
        if (builder.Length == 0) return "_";
        string result = builder.ToString();
        return SyntaxFacts.GetKeywordKind(result) != SyntaxKind.None ? "@" + result : result;
    }

    /// <summary>Checks whether a segment is valid in a generated C# namespace.</summary>
    /// <param name="segment">The namespace segment.</param>
    /// <returns>Whether the segment is a valid namespace identifier.</returns>
    private static bool IsNamespaceIdentifier(string segment)
    {
        SyntaxToken token = SyntaxFactory.ParseToken(segment);
        return token.IsKind(SyntaxKind.IdentifierToken) && !token.ContainsDiagnostics && token.Text == segment;
    }

    /// <summary>Selects a valid default namespace for generated classes.</summary>
    /// <param name="proposed">The root namespace configured by the consumer.</param>
    /// <param name="assembly">The assembly name used to derive a fallback namespace.</param>
    /// <returns>The normalized C# namespace.</returns>
    private static string NormalizeNamespace(string proposed, string assembly)
    {
        string name = string.IsNullOrWhiteSpace(proposed) ? assembly : proposed;
        var segments = name.Split('.').Select(NameToIdentifier).ToArray();
        // RootNamespace already contains proper C# capitalization; do not normalize it unnecessarily.
        if (name.Split('.').All(static part => SyntaxFacts.IsValidIdentifier(part))) return name;
        return string.Join(".", segments);
    }

    /// <summary>Escapes a string for use as a C# literal.</summary>
    /// <param name="value">The text to escape.</param>
    /// <returns>The quoted and escaped literal.</returns>
    private static string CSharpString(string value) => SyntaxFactory.Literal(value).Text;

    /// <summary>Escapes text before inserting it in generated XML documentation.</summary>
    /// <param name="value">The text to escape.</param>
    /// <returns>The text with XML-sensitive characters escaped.</returns>
    private static string EscapeXml(string value) => value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    /// <summary>Reports a diagnostic at an XML element or at the first line when no element is available.</summary>
    /// <param name="context">The active source-generation context.</param>
    /// <param name="descriptor">The diagnostic rule.</param>
    /// <param name="input">The source document supplying the diagnostic path.</param>
    /// <param name="element">The XML element with optional line information.</param>
    /// <param name="args">The diagnostic message arguments.</param>
    private static void Report(SourceProductionContext context, DiagnosticDescriptor descriptor,
        LocalizationInput input, XElement? element, params object[] args)
    {
        int line = element is IXmlLineInfo lineInfo && lineInfo.HasLineInfo() ? lineInfo.LineNumber : 1;
        Report(context, descriptor, input, line, args);
    }

    /// <summary>Reports a diagnostic at the specified line of a localization input.</summary>
    /// <param name="context">The active source-generation context.</param>
    /// <param name="descriptor">The diagnostic rule.</param>
    /// <param name="input">The source document supplying the diagnostic path.</param>
    /// <param name="line">The one-based line number, or null for the first line.</param>
    /// <param name="args">The diagnostic message arguments.</param>
    private static void Report(SourceProductionContext context, DiagnosticDescriptor descriptor,
        LocalizationInput input, int? line, params object[] args)
    {
        Location location = Location.None;
        if (input.Text is not null)
        {
            int index = Math.Max(0, Math.Min(input.Text.Lines.Count - 1, (line ?? 1) - 1));
            TextLine sourceLine = input.Text.Lines[index];
            var span = new TextSpan(sourceLine.Start, 0);
            location = Location.Create(input.Path, span, input.Text.Lines.GetLinePositionSpan(span));
        }
        context.ReportDiagnostic(Diagnostic.Create(descriptor, location, args));
    }

    /// <summary>Creates a mandatory localization error diagnostic.</summary>
    /// <param name="id">The stable diagnostic identifier.</param>
    /// <param name="title">The diagnostic title.</param>
    /// <param name="message">The diagnostic message format.</param>
    /// <returns>The descriptor used to report the error.</returns>
    private static DiagnosticDescriptor Error(string id, string title, string message) =>
        new DiagnosticDescriptor(id, title, message, "Sasogine.Localization", DiagnosticSeverity.Error, isEnabledByDefault: true);

    /// <summary>Represents a localization additional file and its compiler text.</summary>
    private sealed class LocalizationInput
    {
        /// <summary>Contains the file contents when the compiler could read them.</summary>
        public readonly SourceText? Text;

        /// <summary>Identifies the file for diagnostics and generated filenames.</summary>
        public readonly string Path;

        /// <summary>Captures a file supplied to the generator.</summary>
        /// <param name="path">The path of the file.</param>
        /// <param name="text">The contents, or null when the compiler could not read them.</param>
        public LocalizationInput(string path, SourceText? text)
        {
            Path = path;
            Text = text;
        }
    }

    /// <summary>Contains parsed dictionary metadata and indexed entries.</summary>
    private sealed class DictionaryDocument
    {
        /// <summary>Indicates whether the document defines the authoritative keys.</summary>
        public readonly bool IsTemplate;

        /// <summary>Indexes the document's leaves by key using the runtime's case-insensitive comparison.</summary>
        public readonly Dictionary<string, DictionaryEntry> Entries = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>Identifies the source file for diagnostics.</summary>
        public readonly LocalizationInput Input;

        /// <summary>Contains the parsed dictionary element.</summary>
        public readonly XElement Root;

        /// <summary>Identifies the language of the dictionary.</summary>
        public readonly string Language;

        /// <summary>Identifies the dictionary across languages.</summary>
        public readonly string Name;

        /// <summary>Specifies the generated namespace when supplied by the template.</summary>
        public readonly string? Namespace;

        /// <summary>Captures parsed metadata before indexing the dictionary entries.</summary>
        /// <param name="input">The file containing the dictionary.</param>
        /// <param name="root">The dictionary document element.</param>
        /// <param name="name">The name shared by the template and its translations.</param>
        /// <param name="language">The language declared in the XML.</param>
        /// <param name="isTemplate">Whether the input defines the authoritative keys.</param>
        /// <param name="declaredNamespace">The namespace override, if supplied by the template.</param>
        public DictionaryDocument(LocalizationInput input, XElement root, string name, string language, bool isTemplate,
            string? declaredNamespace)
        {
            Input = input;
            Root = root;
            Name = name;
            Language = language;
            IsTemplate = isTemplate;
            Namespace = declaredNamespace;
        }
    }

    /// <summary>Records the location and kind of a dictionary leaf.</summary>
    private sealed class DictionaryEntry
    {
        /// <summary>Indicates whether the entry refers to an asset source.</summary>
        public readonly bool IsAsset;

        /// <summary>Contains the original entry and its diagnostic location.</summary>
        public readonly XElement Element;

        /// <summary>Captures a validated XML leaf for later comparison and generation.</summary>
        /// <param name="element">The source element.</param>
        /// <param name="isAsset">Whether the element refers to an asset.</param>
        public DictionaryEntry(XElement element, bool isAsset)
        {
            Element = element;
            IsAsset = isAsset;
        }
    }

    /// <summary>Represents a class of typed keys in the generated hierarchy.</summary>
    private sealed class ClassNode
    {
        /// <summary>Contains the generated classes for nested sections.</summary>
        public readonly List<ClassNode> Classes = new();

        /// <summary>Contains the typed entries declared in the class.</summary>
        public readonly List<GeneratedField> Fields = new();

        /// <summary>Contains the C# identifier of the class.</summary>
        public readonly string Name;

        /// <summary>Creates a generated key class with no members.</summary>
        /// <param name="name">The generated identifier.</param>
        public ClassNode(string name)
        {
            Name = name;
        }
    }

    /// <summary>Describes a generated typed key and its initializer.</summary>
    private sealed class GeneratedField
    {
        /// <summary>Contains the generated field identifier.</summary>
        public readonly string Name;

        /// <summary>Contains the fully qualified entry type.</summary>
        public readonly string Type;

        /// <summary>Contains the initializer expression.</summary>
        public readonly string Value;

        /// <summary>Captures a declaration for source emission.</summary>
        /// <param name="name">The generated field identifier.</param>
        /// <param name="type">The fully qualified entry type.</param>
        /// <param name="value">The C# initializer expression.</param>
        public GeneratedField(string name, string type, string value)
        {
            Name = name;
            Type = type;
            Value = value;
        }
    }

    /// <summary>Describes an eligible resource source constructor and its alias.</summary>
    private sealed class SourceType
    {
        /// <summary>Indicates whether the constructor needs the consumer assembly.</summary>
        public readonly bool UseConsumerAssembly;

        /// <summary>Contains the provider's simple assembly name.</summary>
        public readonly string AssemblyName;

        /// <summary>Contains the XML alias of the source.</summary>
        public readonly string Name;

        /// <summary>Contains the fully qualified implementation type.</summary>
        public readonly string TypeName;

        /// <summary>Captures the information needed for a generated source factory.</summary>
        /// <param name="name">The XML alias of the source.</param>
        /// <param name="typeName">The qualified C# implementation type.</param>
        /// <param name="assemblyName">The provider's simple assembly name.</param>
        /// <param name="useConsumerAssembly">Whether to supply the consumer assembly when constructing the source.</param>
        public SourceType(string name, string typeName, string assemblyName, bool useConsumerAssembly)
        {
            Name = name;
            TypeName = typeName;
            AssemblyName = assemblyName;
            UseConsumerAssembly = useConsumerAssembly;
        }
    }
}
