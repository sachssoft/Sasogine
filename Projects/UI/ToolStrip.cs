namespace Sachssoft.Engine.Controls;
/// <summary>
/// Groups arbitrary controls inside a toolbar. An oversized group can also wrap its own controls.
/// </summary>
public partial class ToolStrip : WrapPanel
{

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ToolStrip";

    /// <inheritdoc/>
    protected override bool DrawsDecoration => true;

}
