using Microsoft.Xna.Framework.Input;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// A button that selects itself exclusively within its parent or an explicitly named workspace group.
/// </summary>
public partial class SelectorButton : ToggleButtonBase
{
    /// <summary>Identifies changes to GroupName.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs GroupNameChangedArgs = new(nameof(GroupName));

    /// <summary>Stores the styled or locally assigned exclusive selection group name.</summary>
    private StyleProperty<string> _styleGroupName = new(string.Empty);

    /// <summary>Creates an unchecked selector button.</summary>
    public SelectorButton()
    {
    }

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

    /// <inheritdoc/>
    protected override void ChangeCheckedState() => IsChecked = true;

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed)
    {
        base.OnUpdate(elapsed);
        if (IsChecked == true)
            OnCheckedChanged();
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var input = args.Input;
        if (input.Type != ControlInputEventType.KeyDown || !IsFocused || input.Key is not (Keys.Left or Keys.Right or Keys.Up or Keys.Down))
        {
            base.OnInput(context, args);
            return;
        }

        Workspace workspace = context.Workspace;
        var controls = workspace.EnumerateControls();
        int start = controls.IndexOf(this);
        int direction = input.Key is Keys.Left or Keys.Up ? -1 : 1;
        if (start >= 0)
        {
            for (int step = 1; step < controls.Count; step++)
            {
                int index = (start + direction * step + controls.Count) % controls.Count;
                if (controls[index] is not SelectorButton other || !SharesGroup(other) || other.Workspace != workspace ||
                    !other.IsAvailable() || !other.IsFocusable || !other.CanExecute || !workspace.IsInActiveScope(other))
                    continue;

                workspace.Focus(other);
                other.PerformClick();
                break;
            }
        }
        args.Handled = true;
    }

    /// <inheritdoc/>
    protected override void OnCheckedChanged()
    {
        if (IsChecked != true || Workspace is null)
            return;
        foreach (Control node in Workspace.EnumerateControls())
            if (node is SelectorButton other && other != this && other.IsChecked == true && SharesGroup(other))
                other.IsChecked = false;
    }

    /// <summary>Determines whether another selector participates in the same exclusive group.</summary>
    /// <param name="other">The selector to compare.</param>
    /// <returns>True when both selectors use the same named group or unnamed parent group.</returns>
    private bool SharesGroup(SelectorButton other) =>
        GroupName.Length > 0 ? other.GroupName == GroupName : other.GroupName.Length == 0 && other.Parent == Parent;

    /// <summary>
    /// Applies this control's explicit style values without replacing local assignments.
    /// </summary>
    /// <param name="style">The style containing the values to apply.</param>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(GroupName):
                    if (_styleGroupName.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(GroupNameChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(GroupName):
                return _styleGroupName.HasLocalValue;
            default:
                return base.IsStyleLocal(property);
        }
    }

    /// <summary>
    /// Removes a local override and restores the current style value.
    /// </summary>
    /// <param name="property">The style property whose local value is cleared.</param>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(GroupName):
                if (_styleGroupName.ClearLocal())
                    NotifyPropertyChanged(GroupNameChangedArgs);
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
        if (_styleGroupName.BeginStyle(string.Empty))
            NotifyPropertyChanged(GroupNameChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleGroupName.CommitStyle())
            NotifyPropertyChanged(GroupNameChangedArgs);
    }
}
