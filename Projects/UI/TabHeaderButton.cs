namespace Sachssoft.Engine.Controls;

/// <summary>Displays tab header data with a font-line-aligned text presenter.</summary>
internal sealed class TabHeaderButton : ToggleButton
{
    /// <inheritdoc/>
    protected override TextBlock CreateTextPresenter(string text) => new TabHeaderCaption { Text = text };
}
