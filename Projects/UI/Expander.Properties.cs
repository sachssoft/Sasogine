namespace Sachssoft.Engine.Controls;

public partial class Expander
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "Expander";

    /// <inheritdoc/>
    protected override bool ShowsContent => IsExpanded;

    /// <summary>
    /// Gets or sets whether the group content is expanded and visible; defaults to true.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public bool IsExpanded
    {
        get => _IsExpanded.Value;
        set
        {
            if (_IsExpanded.SetLocal(value))
                NotifyPropertyChanged(IsExpandedArgs);
        }
    }
}
