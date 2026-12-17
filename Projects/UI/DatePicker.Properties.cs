using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System;
using System.Globalization;

namespace Sachssoft.Engine.Controls;

public partial class DatePicker
{
    /// <summary>
    /// Gets or sets the selected date, or null.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public DateOnly? SelectedDate
    {
        get => ConfigSelectedDate;
        set
        {
            if (value is DateOnly d && (d < ConfigMinimumDate || d > ConfigMaximumDate))
                throw new ArgumentOutOfRangeException(nameof(value));
            ConfigSelectedDate = value;
            _dirty = false;
            Notify();
            Sync();
        }
    }

    /// <summary>
    /// Gets the editor.
    /// </summary>
    public TextBox Editor => _editor;

    /// <summary>
    /// Gets the open calendar.
    /// </summary>
    public Calendar? Calendar => _popup;

    /// <summary>
    /// Gets whether the calendar is open.
    /// </summary>
    public bool IsDropDownOpen => _popup is not null;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "DatePicker";

    private CultureInfo Culture => ConfigCultureName.Length == 0 ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(ConfigCultureName);

    internal bool ConfigIsReadOnly
    {
        get => _styleIsReadOnly.Value;
        set
        {
            if (_styleIsReadOnly.SetLocal(value))
                NotifyPropertyChanged(IsReadOnlyChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets IsReadOnly; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsReadOnly { get => ConfigIsReadOnly; set => ConfigIsReadOnly = value; }

    internal string ConfigCultureName
    {
        get => _styleCultureName.Value;
        set
        {
            if (_styleCultureName.SetLocal(value))
                NotifyPropertyChanged(CultureNameChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets CultureName; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string CultureName { get => ConfigCultureName; set => ConfigCultureName = value; }

    internal DateOnly? ConfigSelectedDate
    {
        get => _styleSelectedDate.Value;
        set
        {
            if (_styleSelectedDate.SetLocal(value))
                NotifyPropertyChanged(SelectedDateChangedArgs);
        }
    }

    internal DateOnly ConfigDisplayMonth
    {
        get => _styleDisplayMonth.Value;
        set
        {
            if (_styleDisplayMonth.SetLocal(value))
                NotifyPropertyChanged(DisplayMonthChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets DisplayMonth; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public DateOnly DisplayMonth { get => ConfigDisplayMonth; set => ConfigDisplayMonth = value; }

    internal DateOnly ConfigMinimumDate
    {
        get => _styleMinimumDate.Value;
        set
        {
            if (_styleMinimumDate.SetLocal(value))
                NotifyPropertyChanged(MinimumDateChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets MinimumDate; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public DateOnly MinimumDate { get => ConfigMinimumDate; set => ConfigMinimumDate = value; }

    internal DateOnly ConfigMaximumDate
    {
        get => _styleMaximumDate.Value;
        set
        {
            if (_styleMaximumDate.SetLocal(value))
                NotifyPropertyChanged(MaximumDateChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets MaximumDate; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public DateOnly MaximumDate { get => ConfigMaximumDate; set => ConfigMaximumDate = value; }

    internal DateOnly? ConfigToday
    {
        get => _styleToday.Value;
        set
        {
            if (_styleToday.SetLocal(value))
                NotifyPropertyChanged(TodayChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets Today; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public DateOnly? Today { get => ConfigToday; set => ConfigToday = value; }

    internal DayOfWeek ConfigFirstDayOfWeek
    {
        get => _styleFirstDayOfWeek.Value;
        set
        {
            if (_styleFirstDayOfWeek.SetLocal(value))
                NotifyPropertyChanged(FirstDayOfWeekChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets FirstDayOfWeek; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public DayOfWeek FirstDayOfWeek { get => ConfigFirstDayOfWeek; set => ConfigFirstDayOfWeek = value; }

    internal string ConfigDateFormat
    {
        get => _styleDateFormat.Value;
        set
        {
            if (_styleDateFormat.SetLocal(value))
                NotifyPropertyChanged(DateFormatChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets DateFormat; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string DateFormat { get => ConfigDateFormat; set => ConfigDateFormat = value; }
}
