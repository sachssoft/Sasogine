namespace Sachssoft.Engine.Controls;

/// <summary>
/// A button that toggles between checked and unchecked, optionally cycling through an indeterminate state.
/// </summary>
public partial class ToggleButton : ToggleButtonBase
{
    /// <summary>Identifies changes to IsThreeState.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs IsThreeStateChangedArgs = new(nameof(IsThreeState));

    /// <summary>Stores whether interactive activation cycles through three states.</summary>
    private StyleProperty<bool> _styleIsThreeState = new(false);

    /// <summary>
    /// Initializes a new instance of the <see cref="ToggleButton"/> class.
    /// </summary>
    public ToggleButton()
    {
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(ToggleButton);

    /// <summary>
    /// Gets or sets whether activation cycles through checked, mixed and unchecked states.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsThreeState
    {
        get => ConfigIsThreeState;
        set => ConfigIsThreeState = value;
    }

    /// <summary>Gets or locally assigns whether activation supports the mixed state.</summary>
    internal bool ConfigIsThreeState
    {
        get => _styleIsThreeState.Value;
        set
        {
            if (_styleIsThreeState.SetLocal(value))
                NotifyPropertyChanged(IsThreeStateChangedArgs);
        }
    }

    /// <inheritdoc/>
    protected override void ChangeCheckedState() => IsChecked = IsThreeState ? IsChecked is false ? true : IsChecked is true ? null : false : IsChecked != true;

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);

        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(IsThreeState):
                    if (_styleIsThreeState.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(IsThreeStateChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(IsThreeState):
                if (_styleIsThreeState.ClearLocal())
                    NotifyPropertyChanged(IsThreeStateChangedArgs);
                return;

            default:
                base.ResetStyleProperty(property);
                return;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();

        if (_styleIsThreeState.BeginStyle(false))
            NotifyPropertyChanged(IsThreeStateChangedArgs);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();

        if (_styleIsThreeState.CommitStyle())
            NotifyPropertyChanged(IsThreeStateChangedArgs);
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(IsThreeState):
                return _styleIsThreeState.HasLocalValue;
            default:
                return base.IsStyleLocal(property);
        }
    }
}
