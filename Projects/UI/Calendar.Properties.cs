using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace Sachssoft.Engine.Controls;

public partial class Calendar
{
    /// <summary>
    /// Gets or sets the selected date within configured bounds.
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
            if (value is DateOnly date)
                DisplayMonth = date;
            Notify();
        }
    }

    /// <summary>
    /// Gets or sets the month to display.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public  DateOnly DisplayMonth
    {
        get => ConfigDisplayMonth;
        set => ConfigDisplayMonth = new DateOnly(value.Year, value.Month, 1);
    }

    /// <summary>
    /// Gets dates in the visible six-week grid; null represents a date outside DateOnly limits.
    /// </summary>
    public IReadOnlyList<DateOnly?> VisibleDates => _dateView;

    /// <summary>
    /// Gets the day buttons.
    /// </summary>
    public IReadOnlyList<Button> DayButtons => _dayView;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "Calendar";

    private CultureInfo Culture => ConfigCultureName.Length == 0 ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(ConfigCultureName);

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
}
