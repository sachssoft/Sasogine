using System.Globalization;

namespace Sachssoft.Engine.Controls;

public sealed partial class TimePicker
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(TimePicker);

    /// <summary>Gets the editable time text field.</summary>
    public TextBox Editor => _editor;

    /// <summary>Gets whether a time selection popup is open or awaiting attachment.</summary>
    public bool IsDropDownOpen => _popup is not null;

    /// <summary>Gets or sets the selected time of day, or null for an empty selection.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The time is outside the configured inclusive bounds.</exception>
    [StyleProperty(Category = "Behavior")]
    public TimeOnly? SelectedTime
    {
        get => _styleSelectedTime.Value;
        set
        {
            VerifyTreeMutation();
            if (value is TimeOnly time && !ContainsTime(time))
                throw new ArgumentOutOfRangeException(nameof(value));
            bool changed = _styleSelectedTime.SetLocal(value);
            _dirty = false;
            CloseDropDown();
            if (changed)
                NotifySelection();
            else
                SyncEditor();
        }
    }

    /// <summary>Gets or sets the earliest selectable time of day. Defaults to midnight.</summary>
    [StyleProperty(Category = "Behavior")]
    public TimeOnly MinimumTime
    {
        get => _styleMinimumTime.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleMinimumTime.SetLocal(value))
                NotifyPropertyChanged(MinimumTimeChangedArgs);
        }
    }

    /// <summary>Gets or sets the latest selectable time of day. Defaults to the last tick of the day.</summary>
    [StyleProperty(Category = "Behavior")]
    public TimeOnly MaximumTime
    {
        get => _styleMaximumTime.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleMaximumTime.SetLocal(value))
                NotifyPropertyChanged(MaximumTimeChangedArgs);
        }
    }

    /// <summary>Gets or sets the culture used for formatting and parsing. An empty name uses the invariant culture.</summary>
    [StyleProperty(Category = "Typography")]
    public string CultureName
    {
        get => _styleCultureName.Value;
        set
        {
            VerifyTreeMutation();
            ArgumentNullException.ThrowIfNull(value);
            _ = GetCulture(value);
            if (_styleCultureName.SetLocal(value))
                NotifyPropertyChanged(CultureNameChangedArgs);
        }
    }

    /// <summary>Gets or sets the time display and input format. An empty format uses HH:mm or HH:mm:ss according to ShowSeconds.</summary>
    [StyleProperty(Category = "Typography")]
    public string TimeFormat
    {
        get => _styleTimeFormat.Value;
        set
        {
            VerifyTreeMutation();
            ArgumentNullException.ThrowIfNull(value);
            ValidateFormat(value);
            if (_styleTimeFormat.SetLocal(value))
                NotifyPropertyChanged(TimeFormatChangedArgs);
        }
    }

    /// <summary>Gets or sets whether to show seconds in the popup and automatic time format. Defaults to false.</summary>
    [StyleProperty(Category = "Appearance")]
    public bool ShowSeconds
    {
        get => _styleShowSeconds.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleShowSeconds.SetLocal(value))
                NotifyPropertyChanged(ShowSecondsChangedArgs);
        }
    }

    /// <summary>Gets or sets the minute spinner increment from 1 through 59. Defaults to one minute.</summary>
    [StyleProperty(Category = "Interaction", Min = 1, Max = 59, Step = 1, Unit = "min")]
    public int MinuteIncrement
    {
        get => _styleMinuteIncrement.Value;
        set
        {
            VerifyTreeMutation();
            ValidateIncrement(value);
            if (_styleMinuteIncrement.SetLocal(value))
                NotifyPropertyChanged(MinuteIncrementChangedArgs);
        }
    }

    /// <summary>Gets or sets whether user editing and the time selection popup are disabled.</summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsReadOnly
    {
        get => _styleIsReadOnly.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleIsReadOnly.SetLocal(value))
                NotifyPropertyChanged(IsReadOnlyChangedArgs);
        }
    }

    /// <summary>Gets the effective culture for parsing and formatting.</summary>
    private CultureInfo Culture => GetCulture(CultureName);

    /// <summary>Gets the actual time format used by the text field.</summary>
    private string EffectiveFormat => TimeFormat.Length == 0 ? ShowSeconds ? "HH:mm:ss" : "HH:mm" : TimeFormat;
}
