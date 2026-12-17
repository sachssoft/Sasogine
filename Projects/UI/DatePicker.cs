using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System;
using System.Globalization;

namespace Sachssoft.Engine.Controls;
/// <summary>
/// Validated date input with a calendar popup owned by the root.
/// </summary>
public partial class DatePicker : ContainerControl
{
    /// <summary>Identifies changes to CultureName.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs CultureNameChangedArgs = new(nameof(CultureName));

    /// <summary>Identifies changes to DateFormat.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs DateFormatChangedArgs = new(nameof(DateFormat));

    /// <summary>Identifies changes to DisplayMonth.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs DisplayMonthChangedArgs = new(nameof(DisplayMonth));

    /// <summary>Identifies changes to FirstDayOfWeek.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs FirstDayOfWeekChangedArgs = new(nameof(FirstDayOfWeek));

    /// <summary>Identifies changes to IsReadOnly.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs IsReadOnlyChangedArgs = new(nameof(IsReadOnly));

    /// <summary>Identifies changes to MaximumDate.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MaximumDateChangedArgs = new(nameof(MaximumDate));

    /// <summary>Identifies changes to MinimumDate.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MinimumDateChangedArgs = new(nameof(MinimumDate));

    /// <summary>Identifies changes to SelectedDate.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs SelectedDateChangedArgs = new(nameof(SelectedDate));

    /// <summary>Identifies changes to Today.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TodayChangedArgs = new(nameof(Today));

    /// <summary>Stores editor.</summary>
    private readonly TextBox _editor = new()
    {
        StyleId = "DatePicker.Editor"
    };

    /// <summary>Stores drop.</summary>
    private readonly Button _drop = new()
    {
        Padding = Insets2.Zero
    };

    /// <summary>Stores popup.</summary>
    private Calendar? _popup;

    /// <summary>Stores date.</summary>
    private ChangeTracker<DateOnly?> _date;

    /// <summary>Tracks effective date-culture changes.</summary>
    private ChangeTracker<string> _culture;

    /// <summary>Tracks effective date-format changes.</summary>
    private ChangeTracker<string> _format;

    /// <summary>Stores style display month.</summary>
    private StyleProperty<DateOnly> _styleDisplayMonth = new(new DateOnly(2000, 1, 1));

    /// <summary>Stores style maximum date.</summary>
    private StyleProperty<DateOnly> _styleMaximumDate = new(DateOnly.MaxValue);

    /// <summary>Stores style minimum date.</summary>
    private StyleProperty<DateOnly> _styleMinimumDate = new(DateOnly.MinValue);

    /// <summary>Stores style selected date.</summary>
    private StyleProperty<DateOnly?> _styleSelectedDate = new(null);

    /// <summary>Stores style today.</summary>
    private StyleProperty<DateOnly?> _styleToday = new(null);

    /// <summary>Stores style first day of week.</summary>
    private StyleProperty<DayOfWeek> _styleFirstDayOfWeek = new(DayOfWeek.Monday);

    /// <summary>Stores style is read only.</summary>
    private StyleProperty<bool> _styleIsReadOnly = new(false);

    /// <summary>Stores style culture name.</summary>
    private StyleProperty<string> _styleCultureName = new(string.Empty);

    /// <summary>Stores style date format.</summary>
    private StyleProperty<string> _styleDateFormat = new("yyyy-MM-dd");

    /// <summary>Indicates that cached content needs refreshing.</summary>
    private bool _dirty;

    /// <summary>Prevents feedback during synchronization.</summary>
    private bool _syncing;

    /// <summary>Tracks the prior focus state.</summary>
    private bool _wasFocused;

    /// <summary>
    /// Occurs after the date changes.
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    /// Creates a date picker.
    /// </summary>
    public DatePicker() : base()
    {
        _drop.Content = new ControlGlyph(ControlGlyphKind.Calendar);
        base.Add(_editor);
        base.Add(_drop);
        _drop.Clicked += (_, _) =>
        {
            if (IsDropDownOpen)
                CloseDropDown();
            else
                OpenDropDown();
        };
        _editor.Submitted += (_, _) => CommitEdit();
        _editor.TextChanged += (_, _) =>
        {
            if (!_syncing)
            {
                _dirty = true;
                _editor.HasError = !TryRead(out _);
            }
        };
    }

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

    private void Notify()
    {
        bool ready = _date.WasEnsured;
        bool changed = _date.EnsureChange(SelectedDate);
        if (ready && changed)
            SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool TryRead(out DateOnly? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(_editor.Text))
            return true;
        if (!DateOnly.TryParseExact(_editor.Text, ConfigDateFormat, Culture, DateTimeStyles.None, out DateOnly date) || date < ConfigMinimumDate || date > ConfigMaximumDate)
            return false;
        value = date;
        return true;
    }

    private void Sync()
    {
        if (_dirty)
            return;
        _syncing = true;
        try
        {
            _editor.Text = SelectedDate?.ToString(ConfigDateFormat, Culture) ?? "";
            _editor.Placeholder = ConfigDateFormat;
            _editor.HasError = false;
        }
        finally
        {
            _syncing = false;
        }
    }

    /// <summary>
    /// Commits valid text. Invalid or read-only input leaves the selected date unchanged.
    /// </summary>
    /// <returns>True when no draft remains or the draft was successfully committed.</returns>
    public bool CommitEdit()
    {
        if (!_dirty)
            return true;
        if (ConfigIsReadOnly)
            return false;
        if (!TryRead(out DateOnly? value))
        {
            _editor.HasError = true;
            return false;
        }

        SelectedDate = value;
        return true;
    }

    /// <summary>
    /// Opens a calendar without borrowing content from another tree.
    /// </summary>
    public void OpenDropDown()
    {
        if (Workspace is not Workspace workspace || IsDropDownOpen || !IsAvailable() || ConfigIsReadOnly || !workspace.IsInActiveScope(this))
            return;
        if (_dirty)
            CommitEdit();
        if (Workspace != workspace || IsDropDownOpen || !IsAvailable() || ConfigIsReadOnly || !workspace.IsInActiveScope(this))
            return;
        var calendar = new Calendar
        {
            SelectedDate = SelectedDate,
            DisplayMonth = SelectedDate ?? ConfigDisplayMonth,
            MinimumDate = ConfigMinimumDate,
            MaximumDate = ConfigMaximumDate,
            Today = ConfigToday,
            FirstDayOfWeek = ConfigFirstDayOfWeek,
            CultureName = ConfigCultureName,
            Width = 310,
            Height = 292
        };
        _popup = calendar;
        calendar.SelectionChanged += (_, _) =>
        {
            if (!ConfigIsReadOnly && IsAvailable())
                SelectedDate = calendar.SelectedDate;
            CloseDropDown();
        };
        try
        {
            workspace.ShowAnchoredPopup(calendar, this, () =>
            {
                _popup = null;
                ConfigDisplayMonth = calendar.DisplayMonth;
            });
        }
        catch
        {
            _popup = null;
            throw;
        }
    }

    /// <summary>
    /// Closes the calendar and restores focus through the root.
    /// </summary>
    public void CloseDropDown()
    {
        if (_popup is Calendar popup)
            popup.RootOwner?.ClosePopup(popup);
    }

    /// <inheritdoc/>
    protected override void OnDetached()
    {
        CloseDropDown();
        base.OnDetached();
    }

    /// <inheritdoc/>
    internal override void Prepare()
    {
        base.Prepare();
        if (ConfigMinimumDate > ConfigMaximumDate || SelectedDate is DateOnly d && (d < ConfigMinimumDate || d > ConfigMaximumDate))
            throw new InvalidOperationException("Invalid date picker bounds.");
        _format.EnsureChange(ConfigDateFormat);
        _culture.EnsureChange(ConfigCultureName);
        Notify();
        if (ConfigIsReadOnly)
            _dirty = false;
        Sync();
        _editor.IsReadOnly = ConfigIsReadOnly;
        _drop.IsEnabled = !ConfigIsReadOnly;
        if (!IsAvailable() || ConfigIsReadOnly)
            CloseDropDown();
        if (_popup is Calendar calendar)
        {
            calendar.MinimumDate = ConfigMinimumDate;
            calendar.MaximumDate = ConfigMaximumDate;
            calendar.FirstDayOfWeek = ConfigFirstDayOfWeek;
            calendar.CultureName = ConfigCultureName;
            calendar.Today = ConfigToday;
        }
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        _editor.Measure(context, available);
        _drop.Measure(context, available);
        return new Size2(MathF.Min(190, available.Width), MathF.Min(36, available.Height));
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 b)
    {
        float width = MathF.Min(32, b.Width);
        _editor.Arrange(new Bounds2(b.X, b.Y, MathF.Max(0, b.Width - width), b.Height), true);
        _drop.Arrange(new Bounds2(b.Right - width, b.Y, width, b.Height), true);
    }

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed)
    {
        if (_wasFocused && !_editor.IsFocused && _dirty && !IsDropDownOpen && !ConfigIsReadOnly)
            CommitEdit();
        _wasFocused = _editor.IsFocused;
        if (!IsAvailable() || ConfigIsReadOnly)
            CloseDropDown();
    }

    /// <inheritdoc/>
    protected override void OnPreviewInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var e = args.Input;
        if (e.Type == ControlInputEventType.KeyDown && (e.Key == Keys.F4 || e.Alt && e.Key == Keys.Down))
        {
            if (IsDropDownOpen)
                CloseDropDown();
            else
                OpenDropDown();
            args.Handled = true;
        }
        else if (e.Type == ControlInputEventType.KeyDown && e.Key == Keys.Escape)
        {
            _dirty = false;
            Sync();
            CloseDropDown();
            args.Handled = true;
        }
    }

    /// <summary>
    /// Applies this control's explicit style values without replacing local assignments.
    /// </summary>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(IsReadOnly):
                    if (_styleIsReadOnly.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(IsReadOnlyChangedArgs);
                    break;
                case nameof(CultureName):
                    if (_styleCultureName.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(CultureNameChangedArgs);
                    break;
                case nameof(SelectedDate):
                    if (_styleSelectedDate.Apply(Converters.Convert<DateOnly?>("NullableDate", entry.Value)))
                        NotifyPropertyChanged(SelectedDateChangedArgs);
                    break;
                case nameof(DisplayMonth):
                    if (_styleDisplayMonth.Apply(Converters.Convert<DateOnly>("Date", entry.Value)))
                        NotifyPropertyChanged(DisplayMonthChangedArgs);
                    break;
                case nameof(MinimumDate):
                    if (_styleMinimumDate.Apply(Converters.Convert<DateOnly>("Date", entry.Value)))
                        NotifyPropertyChanged(MinimumDateChangedArgs);
                    break;
                case nameof(MaximumDate):
                    if (_styleMaximumDate.Apply(Converters.Convert<DateOnly>("Date", entry.Value)))
                        NotifyPropertyChanged(MaximumDateChangedArgs);
                    break;
                case nameof(Today):
                    if (_styleToday.Apply(Converters.Convert<DateOnly?>("NullableDate", entry.Value)))
                        NotifyPropertyChanged(TodayChangedArgs);
                    break;
                case nameof(FirstDayOfWeek):
                    if (_styleFirstDayOfWeek.Apply(Converters.Convert<DayOfWeek>("DayOfWeek", entry.Value)))
                        NotifyPropertyChanged(FirstDayOfWeekChangedArgs);
                    break;
                case nameof(DateFormat):
                    if (_styleDateFormat.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(DateFormatChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(IsReadOnly):
                return _styleIsReadOnly.HasLocalValue;
            case nameof(CultureName):
                return _styleCultureName.HasLocalValue;
            case nameof(SelectedDate):
                return _styleSelectedDate.HasLocalValue;
            case nameof(DisplayMonth):
                return _styleDisplayMonth.HasLocalValue;
            case nameof(MinimumDate):
                return _styleMinimumDate.HasLocalValue;
            case nameof(MaximumDate):
                return _styleMaximumDate.HasLocalValue;
            case nameof(Today):
                return _styleToday.HasLocalValue;
            case nameof(FirstDayOfWeek):
                return _styleFirstDayOfWeek.HasLocalValue;
            case nameof(DateFormat):
                return _styleDateFormat.HasLocalValue;
            default:
                return base.IsStyleLocal(property);
        }
    }

    /// <summary>
    /// Removes a local override and restores the current style value.
    /// </summary>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(IsReadOnly):
                if (_styleIsReadOnly.ClearLocal())
                    NotifyPropertyChanged(IsReadOnlyChangedArgs);
                return;
            case nameof(CultureName):
                if (_styleCultureName.ClearLocal())
                    NotifyPropertyChanged(CultureNameChangedArgs);
                return;
            case nameof(SelectedDate):
                if (_styleSelectedDate.ClearLocal())
                    NotifyPropertyChanged(SelectedDateChangedArgs);
                return;
            case nameof(DisplayMonth):
                if (_styleDisplayMonth.ClearLocal())
                    NotifyPropertyChanged(DisplayMonthChangedArgs);
                return;
            case nameof(MinimumDate):
                if (_styleMinimumDate.ClearLocal())
                    NotifyPropertyChanged(MinimumDateChangedArgs);
                return;
            case nameof(MaximumDate):
                if (_styleMaximumDate.ClearLocal())
                    NotifyPropertyChanged(MaximumDateChangedArgs);
                return;
            case nameof(Today):
                if (_styleToday.ClearLocal())
                    NotifyPropertyChanged(TodayChangedArgs);
                return;
            case nameof(FirstDayOfWeek):
                if (_styleFirstDayOfWeek.ClearLocal())
                    NotifyPropertyChanged(FirstDayOfWeekChangedArgs);
                return;
            case nameof(DateFormat):
                if (_styleDateFormat.ClearLocal())
                    NotifyPropertyChanged(DateFormatChangedArgs);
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
        if (_styleIsReadOnly.BeginStyle(false))
            NotifyPropertyChanged(IsReadOnlyChangedArgs);
        if (_styleCultureName.BeginStyle(string.Empty))
            NotifyPropertyChanged(CultureNameChangedArgs);
        if (_styleSelectedDate.BeginStyle(null))
            NotifyPropertyChanged(SelectedDateChangedArgs);
        if (_styleDisplayMonth.BeginStyle(new DateOnly(2000, 1, 1)))
            NotifyPropertyChanged(DisplayMonthChangedArgs);
        if (_styleMinimumDate.BeginStyle(DateOnly.MinValue))
            NotifyPropertyChanged(MinimumDateChangedArgs);
        if (_styleMaximumDate.BeginStyle(DateOnly.MaxValue))
            NotifyPropertyChanged(MaximumDateChangedArgs);
        if (_styleToday.BeginStyle(null))
            NotifyPropertyChanged(TodayChangedArgs);
        if (_styleFirstDayOfWeek.BeginStyle(DayOfWeek.Monday))
            NotifyPropertyChanged(FirstDayOfWeekChangedArgs);
        if (_styleDateFormat.BeginStyle("yyyy-MM-dd"))
            NotifyPropertyChanged(DateFormatChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleIsReadOnly.CommitStyle())
            NotifyPropertyChanged(IsReadOnlyChangedArgs);
        if (_styleCultureName.CommitStyle())
            NotifyPropertyChanged(CultureNameChangedArgs);
        if (_styleSelectedDate.CommitStyle())
            NotifyPropertyChanged(SelectedDateChangedArgs);
        if (_styleDisplayMonth.CommitStyle())
            NotifyPropertyChanged(DisplayMonthChangedArgs);
        if (_styleMinimumDate.CommitStyle())
            NotifyPropertyChanged(MinimumDateChangedArgs);
        if (_styleMaximumDate.CommitStyle())
            NotifyPropertyChanged(MaximumDateChangedArgs);
        if (_styleToday.CommitStyle())
            NotifyPropertyChanged(TodayChangedArgs);
        if (_styleFirstDayOfWeek.CommitStyle())
            NotifyPropertyChanged(FirstDayOfWeekChangedArgs);
        if (_styleDateFormat.CommitStyle())
            NotifyPropertyChanged(DateFormatChangedArgs);
    }
}
