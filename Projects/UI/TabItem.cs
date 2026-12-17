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

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        if (!context.DrawSkinPart(this, "Content", LocalBounds))
            base.OnDraw(context);
    }
}
