using Sachssoft.Engine.Controls.Drawing;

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
    internal ToggleButton HeaderButton => _headerButton;

    /// <summary>Gets the generated header caption with consistent single-line text alignment.</summary>
    internal TabHeaderCaption HeaderCaption => _headerCaption;

    /// <summary>
    /// Gets or sets the text displayed when no explicit header content is supplied.
    /// </summary>
    public string Header
    {
        get => ConfigHeader;
        set => ConfigHeader = value;
    }

    /// <summary>
    /// Gets whether this page is currently selected.
    /// </summary>
    public bool IsSelected => TabOwner?.SelectedItem == this;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "TabItem";

    /// <summary>Gets or sets the stored tab header text and notifies listeners.</summary>
    internal string ConfigHeader
    {
        get => _storedHeader;
        set => SetNotify(ref _storedHeader, value, HeaderStorageArgs);
    }

    /// <summary>Gets or sets the stored explicit header content through the stable header host.</summary>
    internal Control? ConfigHeaderContent
    {
        get => _storedHeaderContent;
        set
        {
            if (ReferenceEquals(_storedHeaderContent, value))
                return;
            for (Control? ancestor = this; ancestor is not null; ancestor = ancestor.Parent)
                if (ReferenceEquals(ancestor, value))
                    throw new System.InvalidOperationException("Tab header content cannot contain its page or an ancestor.");
            // A stable header presenter owns the custom content even before a tab is shown.
            HeaderButton.Content = value ?? HeaderCaption;
            _storedHeaderContent = value;
            NotifyPropertyChanged(HeaderContentStorageArgs);
        }
    }

    /// <summary>
    /// Gets or sets the custom control displayed in the tab strip; null restores the generated text caption.
    /// </summary>
    public Control? HeaderContent
    {
        get => ConfigHeaderContent;
        set => ConfigHeaderContent = value;
    }
}
