namespace Sachssoft.Engine.Controls;

public partial class SelectorButton
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(SelectorButton);

    /// <summary>
    /// Gets or sets the selection group name. An empty name scopes the group to the parent container.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public string GroupName
    {
        get => ConfigGroupName;
        set => ConfigGroupName = value;
    }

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
