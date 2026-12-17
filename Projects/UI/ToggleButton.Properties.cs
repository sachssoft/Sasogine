namespace Sachssoft.Engine.Controls;

public partial class ToggleButton
{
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
}
