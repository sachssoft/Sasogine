namespace Sachssoft.Engine.Controls;

public partial class TabItem
{
    /// <summary>Gets or sets the tab control that owns this retained page.</summary>
    internal TabControl? TabOwner
    {
        get;
        set;
    }

    /// <summary>Gets the retained toggle button displaying the page header.</summary>
    internal ToggleButton HeaderButton => (ToggleButton)HeaderHost;

    /// <summary>
    /// Gets whether this page is currently selected.
    /// </summary>
    public bool IsSelected => TabOwner?.SelectedItem == this;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "TabItem";
}
