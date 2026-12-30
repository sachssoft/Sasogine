using Sachssoft.Engine;
namespace Sachssoft.Engine.Controls;

/// <summary>
/// Selects one compatible registered asset using the reusable preview list.
/// </summary>
public sealed partial class AssetPickerDialog : Dialog
{
    /// <summary>Retains the shared asset preview and selection list.</summary>
    private readonly AssetView _assets = new();

    /// <summary>Retains the search input.</summary>
    private readonly TextBox _search = new();

    /// <summary>Retains the cancellation button.</summary>
    private readonly Button _cancelButton;

    /// <summary>Retains the initially disabled selection button.</summary>
    private readonly Button _acceptButton = new()
    {
        Content = new TextBlock
        {
            Text = "Select"
        },
        Width = 100,
        IsEnabled = false
    };

    /// <summary>
    /// Creates the search, list and explicit accept/cancel controls.
    /// </summary>
    public AssetPickerDialog()
    {
        var layout = new Grid
        {
            Spacing = 8
        };
        layout.Rows.Add(new GridRow { Height = new GridLength(34) });
        layout.Rows.Add(new GridRow { Height = GridLength.Proportion() });
        layout.Rows.Add(new GridRow { Height = new GridLength(34) });
        Search.TextChanged += (_, _) => Assets.FilterText = Search.Text;
        Assets.SelectionChanged += (_, _) => AcceptButton.IsEnabled = Assets.SelectedAsset is not null;
        Assets.ItemDoubleClicked += (_, _) => OnAccept();
        Assets.ItemActivated += (_, _) =>
        {
            if (Assets.IsKeyboardActivation)
                OnAccept();
        };
        AcceptButton.Clicked += (_, _) => OnAccept();
        _cancelButton = new Button
        {
            Content = new TextBlock
            {
                Text = "Cancel"
            },
            Width = 100
        };
        _cancelButton.Clicked += (_, _) => Close();
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8
        };
        buttons.Add(AcceptButton);
        buttons.Add(_cancelButton);
        layout.Children.Add(Search);
        layout.Cells.Put(Search, 0);
        layout.Children.Add(Assets);
        layout.Cells.Put(Assets, 1);
        layout.Children.Add(buttons);
        layout.Cells.Put(buttons, 2);
        Content = layout;
        DefaultButton = AcceptButton;
    }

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
    /// Gets the cancellation button for application-specific captions and content.
    /// </summary>
    public Button CancelButton => _cancelButton;

    /// <summary>
    /// Gets the accepted selection, or null before acceptance.
    /// </summary>
    public AssetItem? SelectedAsset
    {
        get;
        private set;
    }

    /// <inheritdoc/>
    protected override void OnOpening()
    {
        base.OnOpening();
        SelectedAsset = null;
        AcceptButton.IsEnabled = Assets.SelectedAsset is not null;
    }

    /// <inheritdoc/>
    protected override void OnAccept()
    {
        if (Assets.SelectedAsset is not AssetItem asset)
            return;
        SelectedAsset = asset;
        Complete(DialogResult.OK);
    }
}
