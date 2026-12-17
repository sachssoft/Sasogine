using Sachssoft.Engine.Controls.Drawing;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// A retained tab page. Unselected content is detached from frame traversal.
/// </summary>
public partial class TabItem : HeaderContentControl
{
    /// <summary>
    /// Creates a tab page.
    /// </summary>
    public TabItem() : base(new TabHeaderButton { StyleId = "TabControl.Header" })
    {
        HeaderContent = string.Empty;
        HeaderButton.Clicked += (_, _) =>
        {
            if (TabOwner is TabControl owner)
                owner.SelectedIndex = owner.Items.IndexOf(this);
        };
    }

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

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        if (!context.DrawSkinPart(this, "Content", LocalBounds))
            base.OnDraw(context);
    }
}
