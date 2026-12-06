using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace Sachssoft.Sasogine.LocalizationGeneratorTests;

/// <summary>Provides an in-memory localization input to Roslyn.</summary>
/// <param name="path">The input's diagnostic path.</param>
/// <param name="text">The XML document.</param>
internal sealed class TestInput(string path, string text) : AdditionalText
{
    /// <inheritdoc/>
    public override string Path => path;

    /// <inheritdoc/>
    public override SourceText GetText(CancellationToken cancellationToken = default) => SourceText.From(text);
}
