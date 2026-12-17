namespace Sachssoft.Engine.Controls;

/// <summary>
/// A collapsible content group with a keyboard-accessible toggle header.
/// </summary>
public partial class Expander : GroupBox
{
    /// <summary>Identifies changes to IsExpanded.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs IsExpandedArgs = new(nameof(IsExpanded));

    /// <summary>Retains the toggle button that controls expansion.</summary>
    private readonly ExpanderHeaderButton _toggle;

    /// <summary>Stores the style value and local override for the expanded state.</summary>
    private StyleProperty<bool> _IsExpanded = new(true);

    /// <summary>Creates an expanded group with a keyboard-accessible toggle header.</summary>
    public Expander() : this(new ExpanderHeaderButton())
    {
    }

    /// <summary>Creates an expander using the supplied persistent header toggle.</summary>
    /// <param name="toggle">The unowned toggle presenting the collapsible header.</param>
    private Expander(ExpanderHeaderButton toggle) : base(toggle)
    {
        _toggle = toggle;
        _toggle.Clicked += (_, _) => IsExpanded = _toggle.IsChecked == true;
    }

    /// <inheritdoc/>
    internal override void Prepare()
    {
        _toggle.IsChecked = IsExpanded;
        base.Prepare();
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
            switch (entry.Key)
            {
                case nameof(IsExpanded):
                    if (_IsExpanded.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(IsExpandedArgs);
                    break;
            }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(IsExpanded) => _IsExpanded.HasLocalValue,
        _ => base.IsStyleLocal(property)
    };

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(IsExpanded):
                if (_IsExpanded.ClearLocal())
                    NotifyPropertyChanged(IsExpandedArgs);
                break;
            default:
                base.ResetStyleProperty(property);
                break;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
        _IsExpanded.BeginStyle(true);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_IsExpanded.CommitStyle())
            NotifyPropertyChanged(IsExpandedArgs);
    }
}
