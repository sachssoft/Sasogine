using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls.Layouts;
using System.ComponentModel;
using System.Globalization;

namespace Sachssoft.Engine.Controls;

/// <summary>Provides validated time-of-day text input and an anchored popup for selecting hours, minutes and optional seconds.</summary>
/// <remarks>The inclusive time bounds describe one day and must be ordered. The popup uses a 24-hour clock.</remarks>
public sealed partial class TimePicker : ContainerControl
{
    /// <summary>Identifies changes to TimeOutOfRangeText.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TimeOutOfRangeTextChangedArgs = new(nameof(TimeOutOfRangeText));

    /// <summary>Stores the configured TimeOutOfRangeText value.</summary>
    private string _timeOutOfRangeText = "Time is outside the allowed range.";

    /// <summary>Identifies changes to InvalidTimeText.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs InvalidTimeTextChangedArgs = new(nameof(InvalidTimeText));

    /// <summary>Stores the configured InvalidTimeText value.</summary>
    private string _invalidTimeText = "Enter a valid time.";

    /// <summary>Identifies changes to ClearText.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ClearTextChangedArgs = new(nameof(ClearText));

    /// <summary>Stores the configured ClearText value.</summary>
    private string _clearText = "Clear";

    /// <summary>Identifies changes to OKText.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs OKTextChangedArgs = new(nameof(OKText));

    /// <summary>Stores the configured OKText value.</summary>
    private string _oKText = "OK";

    /// <summary>Identifies changes to the culture.</summary>
    private static readonly PropertyChangedEventArgs CultureNameChangedArgs = new(nameof(CultureName));

    /// <summary>Identifies changes to the popup state.</summary>
    private static readonly PropertyChangedEventArgs IsDropDownOpenChangedArgs = new(nameof(IsDropDownOpen));

    /// <summary>Identifies changes to read-only behavior.</summary>
    private static readonly PropertyChangedEventArgs IsReadOnlyChangedArgs = new(nameof(IsReadOnly));

    /// <summary>Identifies changes to the maximum time.</summary>
    private static readonly PropertyChangedEventArgs MaximumTimeChangedArgs = new(nameof(MaximumTime));

    /// <summary>Identifies changes to the minimum time.</summary>
    private static readonly PropertyChangedEventArgs MinimumTimeChangedArgs = new(nameof(MinimumTime));

    /// <summary>Identifies changes to the minute increment.</summary>
    private static readonly PropertyChangedEventArgs MinuteIncrementChangedArgs = new(nameof(MinuteIncrement));

    /// <summary>Identifies changes to the selected time.</summary>
    private static readonly PropertyChangedEventArgs SelectedTimeChangedArgs = new(nameof(SelectedTime));

    /// <summary>Identifies changes to second visibility.</summary>
    private static readonly PropertyChangedEventArgs ShowSecondsChangedArgs = new(nameof(ShowSeconds));

    /// <summary>Identifies changes to the time format.</summary>
    private static readonly PropertyChangedEventArgs TimeFormatChangedArgs = new(nameof(TimeFormat));

    /// <summary>Stores the popup activation button.</summary>
    private readonly Button _drop = new() { StyleId = "TimePicker.DropDown", Padding = Insets2.Zero };

    /// <summary>Stores the editable time text.</summary>
    private readonly TextBox _editor = new() { StyleId = "TimePicker.Editor" };

    /// <summary>Tracks the open or pending popup.</summary>
    private Popup? _popup;

    /// <summary>Stores the inclusive maximum time.</summary>
    private StyleProperty<TimeOnly> _styleMaximumTime = new(TimeOnly.MaxValue);

    /// <summary>Stores the inclusive minimum time.</summary>
    private StyleProperty<TimeOnly> _styleMinimumTime = new(TimeOnly.MinValue);

    /// <summary>Stores the selected time of day.</summary>
    private StyleProperty<TimeOnly?> _styleSelectedTime = new(null);

    /// <summary>Stores whether user editing is disabled.</summary>
    private StyleProperty<bool> _styleIsReadOnly = new(false);

    /// <summary>Stores whether seconds are displayed.</summary>
    private StyleProperty<bool> _styleShowSeconds = new(false);

    /// <summary>Stores the minute spinner increment.</summary>
    private StyleProperty<int> _styleMinuteIncrement = new(1);

    /// <summary>Stores the optional culture name.</summary>
    private StyleProperty<string> _styleCultureName = new(string.Empty);

    /// <summary>Stores the optional time format override.</summary>
    private StyleProperty<string> _styleTimeFormat = new(string.Empty);

    /// <summary>Stores the most recently reported selected time.</summary>
    private TimeOnly? _notifiedTime;

    /// <summary>Indicates that the user has edited the text draft.</summary>
    private bool _dirty;

    /// <summary>Prevents text synchronization from becoming a user edit.</summary>
    private bool _syncing;

    /// <summary>Tracks whether the editor was focused during the previous update.</summary>
    private bool _wasFocused;

    /// <summary>Occurs when the effective selected time changes.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Creates an initially empty time picker.</summary>
    public TimePicker()
    {
        _drop.Content = new ControlGlyph(ControlGlyphKind.Clock);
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
            if (_syncing)
                return;
            _dirty = true;
            _editor.HasError = !TryRead(out _);
        };
        SyncEditor();
    }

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

    /// <summary>
    /// Gets or sets the confirmation caption.
    /// </summary>
    public string OKText
    {
        get => _oKText;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            SetNotify(ref _oKText, value, OKTextChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the caption for clearing the selected time.
    /// </summary>
    public string ClearText
    {
        get => _clearText;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            SetNotify(ref _clearText, value, ClearTextChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the message displayed for invalid time input.
    /// </summary>
    public string InvalidTimeText
    {
        get => _invalidTimeText;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            SetNotify(ref _invalidTimeText, value, InvalidTimeTextChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the message displayed when a time exceeds the configured bounds.
    /// </summary>
    public string TimeOutOfRangeText
    {
        get => _timeOutOfRangeText;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            SetNotify(ref _timeOutOfRangeText, value, TimeOutOfRangeTextChangedArgs);
        }
    }

    /// <summary>Accepts a valid text draft. Invalid or out-of-range text preserves the previous selected time.</summary>
    /// <returns>True when the editor is valid and any pending draft was committed.</returns>
    public bool CommitEdit()
    {
        if (!_dirty)
            return true;
        if (IsReadOnly)
            return false;
        if (!TryRead(out TimeOnly? value))
        {
            _editor.HasError = true;
            return false;
        }

        SelectedTime = value;
        return true;
    }

    /// <summary>Opens a popup anchored to this picker, initialized from the current valid selection.</summary>
    public void OpenDropDown()
    {
        if (Workspace is null || IsDropDownOpen || !IsAvailable() || IsReadOnly)
            return;
        ValidateConfiguration();
        if (_dirty)
            CommitEdit();
        if (Workspace is null || IsDropDownOpen || !IsAvailable() || IsReadOnly)
            return;
        TimeOnly initial = SelectedTime ?? MinimumTime;
        var popup = new Popup { StyleId = "TimePicker.Popup" };
        var body = new StackPanel { Orientation = Orientation.Vertical, Spacing = 6, Padding = Insets2.Zero };
        var fields = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Padding = Insets2.Zero };
        NumericSpinner hour = AddTimeField(fields, "HH", initial.Hour, 23, 1);
        NumericSpinner minute = AddTimeField(fields, "mm", initial.Minute, 59, MinuteIncrement);
        NumericSpinner? second = ShowSeconds ? AddTimeField(fields, "ss", initial.Second, 59, 1) : null;
        body.Add(fields);

        var error = new TextBlock { StyleId = "TimePicker.Error", IsVisible = false };
        body.Add(error);
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Padding = Insets2.Zero };
        var accept = new Button { StyleId = "TimePicker.Action", Content = OKText };
        var clear = new Button { StyleId = "TimePicker.Action", Content = ClearText };
        actions.Add(accept);
        actions.Add(clear);
        body.Add(actions);
        popup.Content = body;
        accept.Clicked += (_, _) =>
        {
            if (!ReferenceEquals(_popup, popup) || IsReadOnly || !IsAvailable())
                return;
            if (!hour.CommitEdit() || !minute.CommitEdit() || second is not null && !second.CommitEdit())
            {
                error.Text = InvalidTimeText;
                error.IsVisible = true;
                return;
            }

            var time = new TimeOnly((int)hour.Value, (int)minute.Value, second is null ? initial.Second : (int)second.Value)
                .Add(TimeSpan.FromTicks(initial.Ticks % TimeSpan.TicksPerSecond));
            if (!ContainsTime(time))
            {
                error.Text = TimeOutOfRangeText;
                error.IsVisible = true;
                return;
            }

            SelectedTime = time;
        };
        clear.Clicked += (_, _) =>
        {
            if (ReferenceEquals(_popup, popup) && IsAvailable() && !IsReadOnly)
                SelectedTime = null;
        };
        popup.Closed += (_, _) =>
        {
            if (!ReferenceEquals(_popup, popup))
                return;
            _popup = null;
            NotifyPropertyChanged(IsDropDownOpenChangedArgs);
        };

        _popup = popup;
        try
        {
            popup.Open(this);
            NotifyPropertyChanged(IsDropDownOpenChangedArgs);
        }
        catch
        {
            _popup = null;
            throw;
        }
    }

    /// <summary>Closes an open or pending time popup without committing its draft.</summary>
    public void CloseDropDown() => _popup?.Close();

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
        ValidateConfiguration();
        SyncEditor();
        _editor.IsReadOnly = IsReadOnly;
        _drop.IsEnabled = !IsReadOnly;
        if (!IsAvailable() || IsReadOnly)
            CloseDropDown();
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(PropertyChangedEventArgs notification)
    {
        if (notification.PropertyName == nameof(IsDropDownOpen))
        {
            InvalidateVisual();
            return;
        }

        base.OnPropertyChanged(notification);
        if (notification.PropertyName is nameof(TimeFormat) or nameof(CultureName) or nameof(ShowSeconds) ||
            notification.PropertyName == nameof(IsReadOnly) && IsReadOnly)
            _dirty = false;
        if (notification.PropertyName is nameof(TimeFormat) or nameof(CultureName) or nameof(ShowSeconds) or nameof(MinuteIncrement) or nameof(MinimumTime) or nameof(MaximumTime) or nameof(IsReadOnly) or nameof(OKText) or nameof(ClearText) or nameof(InvalidTimeText) or nameof(TimeOutOfRangeText))
            CloseDropDown();
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        _editor.Measure(context, available);
        _drop.Measure(context, available);
        return new Size2(MathF.Min(190, available.Width), MathF.Min(36, available.Height));
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 bounds)
    {
        float width = MathF.Min(32, bounds.Width);
        _editor.Arrange(new Bounds2(bounds.X, bounds.Y, MathF.Max(0, bounds.Width - width), bounds.Height), true);
        _drop.Arrange(new Bounds2(bounds.Right - width, bounds.Y, width, bounds.Height), true);
    }

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed)
    {
        if (_wasFocused && !_editor.IsFocused && _dirty && !IsDropDownOpen && !IsReadOnly)
            CommitEdit();
        _wasFocused = _editor.IsFocused;
        if (!IsAvailable() || IsReadOnly)
            CloseDropDown();
    }

    /// <inheritdoc/>
    protected override void OnPreviewInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var input = args.Input;
        if (input.Type != ControlInputEventType.KeyDown)
            return;
        if (input.Key == Keys.F4 || input.Alt && input.Key == Keys.Down)
        {
            if (IsDropDownOpen)
                CloseDropDown();
            else
                OpenDropDown();
            args.Handled = true;
        }
        else if (input.Key == Keys.Escape)
        {
            _dirty = false;
            SyncEditor();
            CloseDropDown();
            args.Handled = true;
        }
    }

    /// <summary>Creates one labeled spinner used by the time popup.</summary>
    /// <param name="fields">The row hosting the time components.</param>
    /// <param name="caption">The component caption.</param>
    /// <param name="value">The initial component value.</param>
    /// <param name="maximum">The largest component value.</param>
    /// <param name="increment">The component's increment.</param>
    /// <returns>The created numeric spinner.</returns>
    private static NumericSpinner AddTimeField(StackPanel fields, string caption, int value, int maximum, int increment)
    {
        var column = new StackPanel { Orientation = Orientation.Vertical, Spacing = 2, Padding = Insets2.Zero };
        column.Add(new TextBlock { Text = caption, TextHorizontalAlignment = LayoutAlignment.Center });
        var spinner = new NumericSpinner { StyleId = "TimePicker.Component", Minimum = 0, Maximum = maximum, Increment = increment, DecimalPlaces = 0, NumberFormat = "00", Width = 78, Value = value };
        column.Add(spinner);
        fields.Add(column);
        return spinner;
    }

    /// <summary>Checks whether a time lies in the inclusive configured interval.</summary>
    /// <param name="time">The candidate time of day.</param>
    /// <returns>True when the candidate lies inside the interval.</returns>
    private bool ContainsTime(TimeOnly time) => time >= MinimumTime && time <= MaximumTime;

    /// <summary>Parses the current text draft and checks the configured bounds.</summary>
    /// <param name="value">The parsed time, or null for empty text.</param>
    /// <returns>True when the text can be committed.</returns>
    private bool TryRead(out TimeOnly? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(_editor.Text))
            return true;
        if (!TimeOnly.TryParseExact(_editor.Text.Trim(), EffectiveFormat, Culture, DateTimeStyles.None, out TimeOnly time) || !ContainsTime(time))
            return false;
        value = time;
        return true;
    }

    /// <summary>Synchronizes display text while preserving an active draft.</summary>
    private void SyncEditor()
    {
        if (_dirty)
            return;
        _syncing = true;
        try
        {
            _editor.Text = SelectedTime?.ToString(EffectiveFormat, Culture) ?? string.Empty;
            _editor.Placeholder = EffectiveFormat;
            _editor.HasError = false;
        }
        finally
        {
            _syncing = false;
        }
    }

    /// <summary>Publishes the effective selection once and invalidates any stale draft.</summary>
    private void NotifySelection()
    {
        TimeOnly? time = SelectedTime;
        if (time == _notifiedTime)
            return;
        _notifiedTime = time;
        _dirty = false;
        SyncEditor();
        NotifyPropertyChanged(SelectedTimeChangedArgs);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Validates coordinated style and local configuration.</summary>
    private void ValidateConfiguration()
    {
        if (MinimumTime > MaximumTime || SelectedTime is TimeOnly time && !ContainsTime(time))
            throw new InvalidOperationException("Invalid time picker bounds.");
        ValidateIncrement(MinuteIncrement);
        ValidateFormat(TimeFormat);
        _ = Culture;
    }

    /// <summary>Validates the specified formatting override.</summary>
    /// <param name="format">The optional time format.</param>
    private void ValidateFormat(string format)
    {
        if (format.Length > 0)
            _ = TimeOnly.MinValue.ToString(format, Culture);
    }

    /// <summary>Resolves an explicit culture or the invariant culture.</summary>
    /// <param name="name">The optional culture name.</param>
    /// <returns>The formatting culture.</returns>
    private static CultureInfo GetCulture(string name) => name.Length == 0 ? CultureInfo.InvariantCulture : CultureInfo.GetCultureInfo(name);

    /// <summary>Rejects minute increments outside the supported range.</summary>
    /// <param name="increment">The requested increment.</param>
    private static void ValidateIncrement(int increment)
    {
        if (increment is < 1 or > 59)
            throw new ArgumentOutOfRangeException(nameof(increment));
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        bool selectionChanged = false;
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(SelectedTime):
                    selectionChanged |= _styleSelectedTime.Apply(Converters.Convert<TimeOnly?>("NullableTime", entry.Value));
                    break;
                case nameof(MinimumTime):
                    if (_styleMinimumTime.Apply(Converters.Convert<TimeOnly>("Time", entry.Value)))
                        NotifyPropertyChanged(MinimumTimeChangedArgs);
                    break;
                case nameof(MaximumTime):
                    if (_styleMaximumTime.Apply(Converters.Convert<TimeOnly>("Time", entry.Value)))
                        NotifyPropertyChanged(MaximumTimeChangedArgs);
                    break;
                case nameof(CultureName):
                    if (_styleCultureName.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(CultureNameChangedArgs);
                    break;
                case nameof(TimeFormat):
                    if (_styleTimeFormat.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(TimeFormatChangedArgs);
                    break;
                case nameof(ShowSeconds):
                    if (_styleShowSeconds.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(ShowSecondsChangedArgs);
                    break;
                case nameof(MinuteIncrement):
                    if (_styleMinuteIncrement.Apply(Converters.Convert<int>("Int32", entry.Value)))
                        NotifyPropertyChanged(MinuteIncrementChangedArgs);
                    break;
                case nameof(IsReadOnly):
                    if (_styleIsReadOnly.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(IsReadOnlyChangedArgs);
                    break;
            }
        }
        if (selectionChanged)
            NotifySelection();
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(SelectedTime) => _styleSelectedTime.HasLocalValue,
        nameof(MinimumTime) => _styleMinimumTime.HasLocalValue,
        nameof(MaximumTime) => _styleMaximumTime.HasLocalValue,
        nameof(CultureName) => _styleCultureName.HasLocalValue,
        nameof(TimeFormat) => _styleTimeFormat.HasLocalValue,
        nameof(ShowSeconds) => _styleShowSeconds.HasLocalValue,
        nameof(MinuteIncrement) => _styleMinuteIncrement.HasLocalValue,
        nameof(IsReadOnly) => _styleIsReadOnly.HasLocalValue,
        _ => base.IsStyleLocal(property)
    };

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(SelectedTime):
                if (_styleSelectedTime.ClearLocal())
                    NotifySelection();
                break;
            case nameof(MinimumTime):
                if (_styleMinimumTime.ClearLocal())
                    NotifyPropertyChanged(MinimumTimeChangedArgs);
                break;
            case nameof(MaximumTime):
                if (_styleMaximumTime.ClearLocal())
                    NotifyPropertyChanged(MaximumTimeChangedArgs);
                break;
            case nameof(CultureName):
                if (_styleCultureName.ClearLocal())
                    NotifyPropertyChanged(CultureNameChangedArgs);
                break;
            case nameof(TimeFormat):
                if (_styleTimeFormat.ClearLocal())
                    NotifyPropertyChanged(TimeFormatChangedArgs);
                break;
            case nameof(ShowSeconds):
                if (_styleShowSeconds.ClearLocal())
                    NotifyPropertyChanged(ShowSecondsChangedArgs);
                break;
            case nameof(MinuteIncrement):
                if (_styleMinuteIncrement.ClearLocal())
                    NotifyPropertyChanged(MinuteIncrementChangedArgs);
                break;
            case nameof(IsReadOnly):
                if (_styleIsReadOnly.ClearLocal())
                    NotifyPropertyChanged(IsReadOnlyChangedArgs);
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
        _styleSelectedTime.BeginStyle(null);
        _styleMinimumTime.BeginStyle(TimeOnly.MinValue);
        _styleMaximumTime.BeginStyle(TimeOnly.MaxValue);
        _styleCultureName.BeginStyle(string.Empty);
        _styleTimeFormat.BeginStyle(string.Empty);
        _styleShowSeconds.BeginStyle(false);
        _styleMinuteIncrement.BeginStyle(1);
        _styleIsReadOnly.BeginStyle(false);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        bool selectionChanged = _styleSelectedTime.CommitStyle();
        if (_styleMinimumTime.CommitStyle())
            NotifyPropertyChanged(MinimumTimeChangedArgs);
        if (_styleMaximumTime.CommitStyle())
            NotifyPropertyChanged(MaximumTimeChangedArgs);
        if (_styleCultureName.CommitStyle())
            NotifyPropertyChanged(CultureNameChangedArgs);
        if (_styleTimeFormat.CommitStyle())
            NotifyPropertyChanged(TimeFormatChangedArgs);
        if (_styleShowSeconds.CommitStyle())
            NotifyPropertyChanged(ShowSecondsChangedArgs);
        if (_styleMinuteIncrement.CommitStyle())
            NotifyPropertyChanged(MinuteIncrementChangedArgs);
        if (_styleIsReadOnly.CommitStyle())
            NotifyPropertyChanged(IsReadOnlyChangedArgs);
        if (selectionChanged)
            NotifySelection();
    }
}
