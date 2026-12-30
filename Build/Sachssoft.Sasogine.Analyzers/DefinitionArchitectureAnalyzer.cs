using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using System;
using System.Collections.Immutable;

namespace Sachssoft.Sasogine.Analyzers;

/// <summary>
/// Enforces the separation of definition data from behavior and persistence.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DefinitionArchitectureAnalyzer : DiagnosticAnalyzer
{
    /// <summary>Rejects dependencies on persistence, direct file access and runtime services.</summary>
    private static readonly DiagnosticDescriptor DependencyRule = new(
        "SASDEF004", "Invalid definition dependency",
        "Definition '{0}' must not depend on '{1}'",
        "Architecture", DiagnosticSeverity.Error, true, customTags: [WellKnownDiagnosticTags.NotConfigurable]);

    /// <summary>Rejects executable helpers concealed inside otherwise permitted members.</summary>
    private static readonly DiagnosticDescriptor HiddenHelperRule = new(
        "SASDEF005", "Hidden definition helper",
        "Definition '{0}' must not contain local functions or anonymous functions",
        "Architecture", DiagnosticSeverity.Error, true, customTags: [WellKnownDiagnosticTags.NotConfigurable]);

    /// <summary>Identifies executable members that are not part of an approved definition contract.</summary>
    private static readonly DiagnosticDescriptor MemberRule = new(
        "SASDEF001", "Invalid definition member",
        "Definition '{0}' must not declare member '{1}' outside its approved definition contracts",
        "Architecture", DiagnosticSeverity.Error, true, customTags: [WellKnownDiagnosticTags.NotConfigurable]);

    /// <summary>Recommends the repository's member declaration order.</summary>
    private static readonly DiagnosticDescriptor OrderRule = new(
        "SASDEF003", "Incorrect definition member order",
        "Member '{0}' is out of the recommended declaration order",
        "Architecture", DiagnosticSeverity.Warning, true, customTags: [WellKnownDiagnosticTags.NotConfigurable]);

    /// <summary>Recommends the dedicated Definitions directory and namespace.</summary>
    private static readonly DiagnosticDescriptor PlacementRule = new(
        "SASDEF002", "Definition outside recommended structure",
        "Definition '{0}' should be located in the Definitions directory and namespace",
        "Architecture", DiagnosticSeverity.Warning, true, customTags: [WellKnownDiagnosticTags.NotConfigurable]);

    /// <summary>The namespace of the engine's definition contracts.</summary>
    private const string ContractNamespace = "Sachssoft.Engine.Components.Definitions.";

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        [MemberRule, PlacementRule, OrderRule, DependencyRule, HiddenHelperRule];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
        context.RegisterSyntaxNodeAction(AnalyzeDeclaration, SyntaxKind.ClassDeclaration, SyntaxKind.StructDeclaration,
            SyntaxKind.RecordDeclaration, SyntaxKind.RecordStructDeclaration, SyntaxKind.InterfaceDeclaration);
    }

    /// <summary>Checks all explicitly declared members of a recognized definition, including partial declarations.</summary>
    /// <param name="context">The symbol analysis context.</param>
    private static void AnalyzeType(SymbolAnalysisContext context)
    {
        var type = (INamedTypeSymbol)context.Symbol;

        if (!IsDefinition(type, context.Compilation))
            return;

        foreach (var member in type.GetMembers())
        {
            if (member.IsImplicitlyDeclared)
                continue;

            bool allowed = member switch
            {
                IPropertySymbol => true,
                IFieldSymbol field => field.DeclaredAccessibility == Accessibility.Private &&
                    field.Type.TypeKind != TypeKind.Delegate,
                IMethodSymbol method => IsAllowedMethod(type, method, context.Compilation),
                _ => false
            };

            if (allowed)
                continue;

            foreach (var location in member.Locations)
            {
                if (location.IsInSource)
                    context.ReportDiagnostic(Diagnostic.Create(MemberRule, location, type.Name, member.Name));
            }
        }
    }

    /// <summary>Checks placement, member order and forbidden references within a definition declaration.</summary>
    /// <param name="context">The syntax analysis context.</param>
    private static void AnalyzeDeclaration(SyntaxNodeAnalysisContext context)
    {
        var declaration = (TypeDeclarationSyntax)context.Node;

        if (context.SemanticModel.GetDeclaredSymbol(declaration, context.CancellationToken) is not INamedTypeSymbol type ||
            !IsDefinition(type, context.SemanticModel.Compilation))
            return;

        string filePath = declaration.SyntaxTree.FilePath;
        string nameSpace = type.ContainingNamespace.ToDisplayString();

        if (!HasSegment(filePath, "Definitions", '/', '\\') || !HasSegment(nameSpace, "Definitions", '.'))
            context.ReportDiagnostic(Diagnostic.Create(PlacementRule, declaration.Identifier.GetLocation(), type.Name));

        int previous = 0;

        foreach (var member in declaration.Members)
        {
            int group = GetMemberGroup(member);

            if (group < previous)
                context.ReportDiagnostic(Diagnostic.Create(OrderRule, member.GetLocation(), GetMemberName(member)));

            previous = Math.Max(previous, group);
        }

        foreach (var node in declaration.DescendantNodes(node => node == declaration || node is not BaseTypeDeclarationSyntax))
        {
            context.CancellationToken.ThrowIfCancellationRequested();

            if (node is LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax)
            {
                context.ReportDiagnostic(Diagnostic.Create(HiddenHelperRule, node.GetLocation(), type.Name));
                continue;
            }

            if (node is not SimpleNameSyntax name)
                continue;

            var symbol = context.SemanticModel.GetSymbolInfo(name, context.CancellationToken).Symbol;

            if (symbol is not null && IsForbiddenDependency(symbol, context.SemanticModel.Compilation))
                context.ReportDiagnostic(Diagnostic.Create(DependencyRule, name.GetLocation(), type.Name, symbol.ToDisplayString()));
        }
    }

    /// <summary>Recognizes definitions using engine contracts, inherited definitions, naming and definition-member metadata.</summary>
    /// <param name="type">The named type to classify.</param>
    /// <param name="compilation">The current compilation.</param>
    /// <returns>Whether the type is a definition.</returns>
    private static bool IsDefinition(INamedTypeSymbol type, Compilation compilation)
    {
        if (type.IsImplicitlyDeclared || type.TypeKind is not (TypeKind.Class or TypeKind.Struct or TypeKind.Interface))
            return false;

        var marker = compilation.GetTypeByMetadataName("Sachssoft.Engine.IDefinition");
        var attribute = compilation.GetTypeByMetadataName(ContractNamespace + "DefinitionMemberAttribute");

        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.Name == "Definition" || current.Name.EndsWith("Definition", StringComparison.Ordinal) ||
                current.Name.EndsWith("DefinitionBase", StringComparison.Ordinal) || Implements(current, marker))
                return true;

            if (attribute is null)
                continue;

            foreach (var member in current.GetMembers())
            {
                foreach (var applied in member.GetAttributes())
                {
                    if (SymbolEqualityComparer.Default.Equals(applied.AttributeClass, attribute))
                        return true;
                }
            }
        }

        return false;
    }

    /// <summary>Determines whether an ordinary member is a genuine permitted system method.</summary>
    /// <param name="type">The definition declaring the method.</param>
    /// <param name="method">The explicitly declared method.</param>
    /// <param name="compilation">The current compilation.</param>
    /// <returns>Whether the method is permitted.</returns>
    private static bool IsAllowedMethod(INamedTypeSymbol type, IMethodSymbol method, Compilation compilation)
    {
        if (method.MethodKind is MethodKind.Constructor or MethodKind.PropertyGet or MethodKind.PropertySet or
            MethodKind.EventAdd or MethodKind.EventRemove or MethodKind.EventRaise)
            return true;

        for (IMethodSymbol? current = method.OverriddenMethod; current is not null; current = current.OverriddenMethod)
        {
            if (current.ContainingType.SpecialType == SpecialType.System_Object &&
                current.Name is "Equals" or "GetHashCode" or "ToString")
                return true;
        }

        return ImplementsMethod(type, method, compilation, ContractNamespace + "IDefinitionCloneable", "Clone", 0) ||
            ImplementsMethod(type, method, compilation, ContractNamespace + "IDefinitionResettable", "Reset", 0) ||
            ImplementsMethod(type, method, compilation, ContractNamespace + "IDefinitionSettingsCopyable", "CopySettingsFrom", 1) ||
            ImplementsMethod(type, method, compilation, ContractNamespace + "IDefinitionMetadata", "GetProperty", 1) ||
            ImplementsMethod(type, method, compilation, ContractNamespace + "IDefinitionMetadata", "GetProperties", 0) ||
            ImplementsMethod(type, method, compilation, "Sachssoft.Engine.Properties.ICustomPropertyProvider", "GetOrCreateCustomProperties", 0);
    }

    /// <summary>Matches a method against the corresponding actual engine interface member, not only its name.</summary>
    /// <param name="type">The definition declaring the method.</param>
    /// <param name="method">The candidate method.</param>
    /// <param name="compilation">The current compilation.</param>
    /// <param name="contractName">The metadata name of the permitted interface.</param>
    /// <param name="memberName">The name of its permitted method.</param>
    /// <param name="parameterCount">The number of parameters in the permitted contract.</param>
    /// <returns>Whether the declaration implements or overrides the permitted contract.</returns>
    private static bool ImplementsMethod(INamedTypeSymbol type, IMethodSymbol method, Compilation compilation,
        string contractName, string memberName, int parameterCount)
    {
        var contract = compilation.GetTypeByMetadataName(contractName);

        if (contract is null || !Implements(type, contract))
            return false;

        foreach (var member in contract.GetMembers(memberName))
        {
            if (member is not IMethodSymbol contractMethod || contractMethod.Parameters.Length != parameterCount ||
                contractMethod.Arity != 0)
                continue;

            if (SymbolEqualityComparer.Default.Equals(method, contractMethod))
                return true;

            var implementation = type.FindImplementationForInterfaceMember(contractMethod);

            for (IMethodSymbol? current = method; current is not null; current = current.OverriddenMethod)
            {
                if (SymbolEqualityComparer.Default.Equals(current, implementation))
                    return true;
            }
        }

        return false;
    }

    /// <summary>Determines whether a type is or implements the specified interface.</summary>
    /// <param name="type">The candidate type.</param>
    /// <param name="contract">The interface symbol, if available.</param>
    /// <returns>Whether the candidate matches the interface.</returns>
    private static bool Implements(INamedTypeSymbol type, INamedTypeSymbol? contract)
    {
        if (contract is null)
            return false;

        if (SymbolEqualityComparer.Default.Equals(type, contract))
            return true;

        foreach (var implemented in type.AllInterfaces)
        {
            if (SymbolEqualityComparer.Default.Equals(implemented, contract))
                return true;
        }

        return false;
    }

    /// <summary>Identifies references to prohibited persistence or runtime-service types and members.</summary>
    /// <param name="symbol">The referenced source symbol.</param>
    /// <param name="compilation">The current compilation.</param>
    /// <returns>Whether the referenced dependency is prohibited.</returns>
    private static bool IsForbiddenDependency(ISymbol symbol, Compilation compilation)
    {
        if (symbol is IAliasSymbol alias)
            symbol = alias.Target;

        var type = symbol as INamedTypeSymbol ?? symbol.ContainingType;

        if (type is null)
            return false;

        string nameSpace = type.ContainingNamespace.ToDisplayString();

        if (HasSegment(nameSpace, "Serialization", '.') || IsNamespace(nameSpace, "System.Text.Json") ||
            IsNamespace(nameSpace, "System.Xml") || (IsNamespace(nameSpace, "System.IO") && type.Name != "Path") ||
            (IsNamespace(nameSpace, "Sachssoft.Documents") && type.Name is "FormatReaderBase" or "FormatWriterBase"))
            return true;

        for (INamedTypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (Implements(current, compilation.GetTypeByMetadataName("Sachssoft.Engine.Components.IComponentService")) ||
                Implements(current, compilation.GetTypeByMetadataName("Sachssoft.Engine.IApplicationContext")) ||
                Implements(current, compilation.GetTypeByMetadataName("Sachssoft.Engine.Scenes.IScene")) ||
                SymbolEqualityComparer.Default.Equals(current, compilation.GetTypeByMetadataName("Sachssoft.Engine.GameApplicationBase")))
                return true;
        }

        return false;
    }

    /// <summary>Checks namespace boundaries without treating unrelated prefixes as matches.</summary>
    /// <param name="value">The namespace being checked.</param>
    /// <param name="prefix">The complete prohibited namespace prefix.</param>
    /// <returns>Whether the namespace matches or is a descendant.</returns>
    private static bool IsNamespace(string value, string prefix) =>
        value == prefix || value.StartsWith(prefix + ".", StringComparison.Ordinal);

    /// <summary>Checks a namespace or source path for an exact segment.</summary>
    /// <param name="value">The namespace or path.</param>
    /// <param name="segment">The required segment.</param>
    /// <param name="separators">The possible segment separators.</param>
    /// <returns>Whether the segment is present.</returns>
    private static bool HasSegment(string value, string segment, params char[] separators)
    {
        foreach (string part in value.Split(separators, StringSplitOptions.RemoveEmptyEntries))
        {
            if (part.Equals(segment, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    /// <summary>Returns the recommended declaration-order group of a member.</summary>
    /// <param name="member">The member declaration.</param>
    /// <returns>The repository's declaration-order group number.</returns>
    private static int GetMemberGroup(MemberDeclarationSyntax member) => member switch
    {
        FieldDeclarationSyntax field when field.Modifiers.Any(SyntaxKind.StaticKeyword) || field.Modifiers.Any(SyntaxKind.ConstKeyword) => 0,
        FieldDeclarationSyntax field when field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword) => 1,
        FieldDeclarationSyntax => 2,
        EventDeclarationSyntax or EventFieldDeclarationSyntax => 3,
        ConstructorDeclarationSyntax => 4,
        PropertyDeclarationSyntax or IndexerDeclarationSyntax => 5,
        MethodDeclarationSyntax or OperatorDeclarationSyntax or ConversionOperatorDeclarationSyntax or DestructorDeclarationSyntax => 6,
        _ => 7
    };

    /// <summary>Obtains a readable member name for an ordering diagnostic.</summary>
    /// <param name="member">The member declaration.</param>
    /// <returns>The declared name or the syntax kind for unnamed declarations.</returns>
    private static string GetMemberName(MemberDeclarationSyntax member) => member switch
    {
        BaseFieldDeclarationSyntax field when field.Declaration.Variables.Count > 0 => field.Declaration.Variables[0].Identifier.ValueText,
        PropertyDeclarationSyntax property => property.Identifier.ValueText,
        MethodDeclarationSyntax method => method.Identifier.ValueText,
        ConstructorDeclarationSyntax constructor => constructor.Identifier.ValueText,
        EventDeclarationSyntax @event => @event.Identifier.ValueText,
        BaseTypeDeclarationSyntax type => type.Identifier.ValueText,
        _ => member.Kind().ToString()
    };
}
