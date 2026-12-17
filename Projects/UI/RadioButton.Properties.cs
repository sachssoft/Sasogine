namespace Sachssoft.Engine.Controls;

public partial class RadioButton
{
    /// <summary>
    /// Gets or sets the selection group name. An empty name scopes the group to the parent container.
    /// </summary>
    public string GroupName
    {
        get => ConfigGroupName;
        set => ConfigGroupName = value;
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "RadioButton";

    /// <summary>Gets or locally assigns the group name used for mutual exclusion.</summary>
    internal string ConfigGroupName
    {
        get => _styleGroupName.Value;
        set
        {
            if (_styleGroupName.SetLocal(value))
                NotifyPropertyChanged(GroupNameChangedArgs);
        }
    }
}
