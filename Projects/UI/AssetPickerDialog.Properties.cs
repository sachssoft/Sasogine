using Sachssoft.Engine;
namespace Sachssoft.Engine.Controls;

public sealed partial class AssetPickerDialog
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "AssetPickerDialog";

    /// <summary>
    /// Gets the shared asset view. Supply its Source and optional Filter before showing.
    /// </summary>
    public AssetView Assets => _assets;

    /// <summary>
    /// Gets the name, identifier and kind search box.
    /// </summary>
    public TextBox Search => _search;

    /// <summary>
    /// Gets the accept button.
    /// </summary>
    public Button AcceptButton => _acceptButton;

    /// <summary>
    /// Gets the accepted selection, or null before acceptance.
    /// </summary>
    public AssetItem? SelectedAsset
    {
        get;
        private set;
    }
}
