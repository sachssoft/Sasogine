using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;
using System;
using System.Collections.Immutable;
using System.Text;
using System.Threading;

namespace Sachssoft.Sasogine.Analyzers;

/// <summary>
/// Prevents source-level suppression attributes from weakening mandatory definition diagnostics.
/// </summary>
/// <remarks>
/// The generated compiler error remains blocking even if a Roslyn suppression attribute suppresses the diagnostic itself.
/// </remarks>
[Generator(LanguageNames.CSharp)]
public sealed class DefinitionSuppressionGuardGenerator : IIncrementalGenerator
{
    /// <summary>Reports a prohibited suppression at the attribute's source location.</summary>
    private static readonly DiagnosticDescriptor SuppressionRule = new(
        "SASDEF006", "Mandatory definition diagnostic suppression",
        "Suppressing mandatory definition diagnostics with suppression attributes is forbidden",
        "Architecture", DiagnosticSeverity.Error, true, customTags: [WellKnownDiagnosticTags.NotConfigurable]);

    /// <inheritdoc/>
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var suppressions = context.SyntaxProvider.CreateSyntaxProvider(
                static (node, _) => node is AttributeSyntax,
                static (syntax, token) => FindSuppression(syntax, token))
            .Where(static location => location is not null)
            .Collect();
        context.RegisterSourceOutput(suppressions, static (production, locations) => Report(production, locations));
    }

    /// <summary>Resolves the real suppression attribute and evaluates its compile-time diagnostic identifier.</summary>
    /// <param name="context">The syntax and semantic context of the attribute.</param>
    /// <param name="cancellationToken">The token used to cancel compiler work.</param>
    /// <returns>The attribute's location if it attempts to suppress a mandatory rule, otherwise null.</returns>
    private static Location? FindSuppression(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var attribute = (AttributeSyntax)context.Node;

        if (attribute.ArgumentList is null ||
            context.SemanticModel.GetSymbolInfo(attribute, cancellationToken).Symbol is not IMethodSymbol constructor)
            return null;

        var compilation = context.SemanticModel.Compilation;
        var suppressMessage = compilation.GetTypeByMetadataName("System.Diagnostics.CodeAnalysis.SuppressMessageAttribute");
        var unconditionalSuppressMessage = compilation.GetTypeByMetadataName("System.Diagnostics.CodeAnalysis.UnconditionalSuppressMessageAttribute");

        if (!SymbolEqualityComparer.Default.Equals(constructor.ContainingType, suppressMessage) &&
            !SymbolEqualityComparer.Default.Equals(constructor.ContainingType, unconditionalSuppressMessage))
            return null;

        if (constructor.Parameters.Length < 2)
            return null;

        string checkIdParameter = constructor.Parameters[1].Name;
        int position = 0;

        foreach (var argument in attribute.ArgumentList.Arguments)
        {
            if (argument.NameEquals is not null)
                continue;

            bool isCheckId = argument.NameColon is not null
                ? argument.NameColon.Name.Identifier.ValueText == checkIdParameter
                : position == 1;
            position++;

            if (!isCheckId)
                continue;

            var constant = context.SemanticModel.GetConstantValue(argument.Expression, cancellationToken);

            if (constant.HasValue && constant.Value is string checkId && IsMandatory(checkId))
                return attribute.GetLocation();
        }

        return null;
    }

    /// <summary>Recognizes a mandatory definition diagnostic, including the guard's own identifier.</summary>
    /// <param name="checkId">The attribute's diagnostic identifier, optionally followed by a title.</param>
    /// <returns>Whether the attribute targets a mandatory definition rule.</returns>
    private static bool IsMandatory(string checkId)
    {
        int separator = checkId.IndexOf(':');
        string id = (separator >= 0 ? checkId.Substring(0, separator) : checkId).Trim();
        return id.Equals("SASDEF001", StringComparison.OrdinalIgnoreCase) ||
            id.Equals("SASDEF004", StringComparison.OrdinalIgnoreCase) ||
            id.Equals("SASDEF005", StringComparison.OrdinalIgnoreCase) ||
            id.Equals("SASDEF006", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Reports targeted attributes and generates a non-suppressible C# compiler error.</summary>
    /// <param name="context">The current generator output context.</param>
    /// <param name="locations">All detected prohibited suppression attributes.</param>
    private static void Report(SourceProductionContext context, ImmutableArray<Location?> locations)
    {
        if (locations.IsDefaultOrEmpty)
            return;

        foreach (var location in locations)
        {
            if (location is not null)
                context.ReportDiagnostic(Diagnostic.Create(SuppressionRule, location));
        }

        context.AddSource("DefinitionSuppressionGuard.g.cs", SourceText.From(
            "// <auto-generated/>\n#error SASDEF006: Suppressing mandatory definition diagnostics is forbidden. Remove the suppression attribute.\n",
            Encoding.UTF8));
    }
}
