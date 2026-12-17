using Sachssoft.Engine.Controls.Drawing;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// A retained tab page. Unselected content is detached from frame traversal.
/// </summary>
public partial class TabItem : ContentControl
{
    /// <summary>Identifies changes to the explicit tab header content.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs HeaderContentStorageArgs = new(nameof(HeaderContent));

    /// <summary>Identifies changes to the tab header text.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs HeaderStorageArgs = new(nameof(Header));

    // Preserve the existing header button and caption construction order.
    /// <summary>Owns the retained header toggle button.</summary>
    private readonly ToggleButton _headerButton = new()
    {
        StyleId = "TabControl.Header"
    };

    /// <summary>Owns the generated default tab header caption.</summary>
    private readonly TabHeaderCaption _headerCaption = new();

    /// <summary>Stores the explicitly assigned header control.</summary>
    private Control? _storedHeaderContent = null;

    /// <summary>Stores the text of the generated tab header.</summary>
    private string _storedHeader = string.Empty;

    /// <summary>
    /// Creates a tab page.
    /// </summary>
    public TabItem()
    {
        HeaderButton.Content = HeaderCaption;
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
