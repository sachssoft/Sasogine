using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// A single-row numeric field with repeat arrows and a shared bar-or-text center.
/// </summary>
public partial class ValueTextBox : ContainerControl
{
    /// <summary>Identifies changes to <see cref="ButtonWidth"/>.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ButtonWidthArgs = new(nameof(ButtonWidth));

    /// <summary>Identifies changes to <see cref="CultureName"/>.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs CultureNameArgs = new(nameof(CultureName));

    /// <summary>Identifies changes to <see cref="IsEditing"/>.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs EditingArgs = new(nameof(IsEditing));

    /// <summary>Identifies changes to <see cref="Maximum"/>.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MaximumArgs = new(nameof(Maximum));

    /// <summary>Identifies changes to <see cref="Minimum"/>.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MinimumArgs = new(nameof(Minimum));

    /// <summary>Identifies changes to <see cref="NumberFormat"/>.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs NumberFormatArgs = new(nameof(NumberFormat));

    /// <summary>Identifies changes to <see cref="Step"/>.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs StepArgs = new(nameof(Step));

    /// <summary>Identifies changes to <see cref="Value"/>.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ValueArgs = new(nameof(Value));

    // Preserve the existing child-construction order.
    /// <summary>Owns the text draft while editing a numeric value.</summary>
    private readonly ValueTextEditor _editor = new()
    {
        StyleId = "ValueTextBox.Editor",
        IsVisible = false
    };

    /// <summary>Displays and drags the committed value outside text editing.</summary>
    private readonly ValueBar _bar = new()
    {
        StyleId = "ValueTextBox.Range"
    };

    /// <summary>Repeats a decrement while the left arrow is held.</summary>
    private readonly RepeatButton _decrease = new()
    {
        StyleId = "ValueTextBox.Arrow"
    };

    /// <summary>Repeats an increment while the right arrow is held.</summary>
    private readonly RepeatButton _increase = new()
    {
        StyleId = "ValueTextBox.Arrow"
    };

    /// <summary>Stores the style value and local override for <see cref="Maximum"/>.</summary>
    private StyleProperty<float> _Maximum = new(100);

    /// <summary>Stores the style value and local override for <see cref="Minimum"/>.</summary>
    private StyleProperty<float> _Minimum = new(0);

    /// <summary>Stores the style value and local override for <see cref="Step"/>.</summary>
    private StyleProperty<float> _Step = new(0);

    /// <summary>Stores the style value and local override for <see cref="Value"/>.</summary>
    private StyleProperty<float> _Value = new(0);

    /// <summary>Stores the style value and local override for <see cref="ButtonWidth"/>.</summary>
    private StyleProperty<float> _buttonWidth = new(28);

    /// <summary>Stores the style value and local override for <see cref="CultureName"/>.</summary>
    private StyleProperty<string> _styleCultureName = new(string.Empty);

    /// <summary>Stores the style value and local override for <see cref="NumberFormat"/>.</summary>
    private StyleProperty<string> _styleNumberFormat = new("0.###");

    /// <summary>Tracks whether the center is displaying an editable text draft.</summary>
    private bool _isEditing;

    /// <summary>Stores the text at the beginning of the current editing session.</summary>
    private string _initialDraft = string.Empty;

    /// <summary>Prevents recursive synchronization from child value notifications.</summary>
    private bool _syncing;

    /// <summary>Caches the value last announced by <see cref="ValueChanged"/>.</summary>
    private float _lastValue = float.NaN;

    /// <summary>Occurs after the clamped, step-aligned value changes.</summary>
    public event EventHandler? ValueChanged;

    /// <summary>
    /// Creates the two repeat arrows and the mutually exclusive center controls.
    /// </summary>
    public ValueTextBox()
    {
        _decrease.Content = new ControlGlyph(ControlGlyphKind.Left);
        _increase.Content = new ControlGlyph(ControlGlyphKind.Right);
        base.Add(_decrease);
        base.Add(_bar);
        base.Add(_editor);
        base.Add(_increase);
        _decrease.Command = new Command(_ => Change(-1), _ => IsEditing || Value > Minimum);
        _increase.Command = new Command(_ => Change(1), _ => IsEditing || Value < Maximum);
        _bar.EditRequested += (_, _) => BeginEdit();
        _bar.ValueChanged += (_, _) =>
        {
            if (!_syncing && Value != _bar.Value)
                Value = _bar.Value;
        };
        _editor.Submitted += (_, _) =>
        {
            if (CommitEdit())
                EndEdit(true);
        };
        _editor.EditingFocusLost += (_, _) =>
        {
            if (IsEditing)
            {
                if (!CommitEdit())
                    ResetText();
                EndEdit(false);
            }
        };
    }

    /// <summary>
    /// Gets or sets the standard or custom numeric display format. Formatting does not change the stored value.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string NumberFormat
    {
        get => _styleNumberFormat.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value != NumberFormat)
                _ = 0f.ToString(value, System.Globalization.CultureInfo.InvariantCulture);
            if (_styleNumberFormat.SetLocal(value))
                NotifyPropertyChanged(NumberFormatArgs);
        }
    }

    /// <summary>
    /// Gets or sets the numeric display culture. Editing also accepts dot and comma decimal separators; grouping is not accepted.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string CultureName
    {
        get => _styleCultureName.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (value != CultureName)
                _ = System.Globalization.CultureInfo.GetCultureInfo(value);
            if (_styleCultureName.SetLocal(value))
                NotifyPropertyChanged(CultureNameArgs);
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "ValueTextBox";

    /// <summary>
    /// Gets the center editor, visible only while entering a number.
    /// </summary>
    public TextBox Editor => _editor;

    /// <summary>
    /// Gets the center range bar, visible outside text editing.
    /// </summary>
    public ValueBar RangeBar => _bar;

    /// <summary>
    /// Gets the repeating decrement button.
    /// </summary>
    public RepeatButton DecreaseButton => _decrease;

    /// <summary>
    /// Gets the repeating increment button.
    /// </summary>
    public RepeatButton IncreaseButton => _increase;

    /// <summary>
    /// Gets whether the center currently accepts text input.
    /// </summary>
    public bool IsEditing => _isEditing;

    /// <summary>
    /// Gets the arrow width in logical pixels, or assigns a local style override.
    /// </summary>
    [StyleProperty(Category = "Layout", Step = 1, Unit = "px")]
    public float ButtonWidth
    {
        get => _buttonWidth.Value;
        set
        {
            if (_buttonWidth.SetLocal(value))
                NotifyPropertyChanged(ButtonWidthArgs);
        }
    }

    /// <summary>
    /// Gets the effective Minimum value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public float Minimum
    {
        get => _Minimum.Value;
        set
        {
            if (_Minimum.SetLocal(value))
                NotifyPropertyChanged(MinimumArgs);
        }
    }

    /// <summary>
    /// Gets the effective Maximum value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public float Maximum
    {
        get => _Maximum.Value;
        set
        {
            if (_Maximum.SetLocal(value))
                NotifyPropertyChanged(MaximumArgs);
        }
    }

    /// <summary>
    /// Gets the effective Step value or assigns a local override.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = 0)]
    public float Step
    {
        get => _Step.Value;
        set
        {
            if (_Step.SetLocal(value))
                NotifyPropertyChanged(StepArgs);
        }
    }

    /// <summary>
    /// Gets the clamped, step-aligned value or assigns a local override without replacing an active text draft.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public float Value
    {
        get => NormalizeValue(_Value.Value);
        set
        {
            if (!float.IsFinite(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            bool changed = _Value.SetLocal(NormalizeValue(value));
            if (changed)
                NotifyPropertyChanged(ValueArgs);
            if (!_syncing)
                Sync(changed);
        }
    }

    /// <summary>
    /// Replaces the bar with the editor, focuses it and selects its formatted value.
    /// </summary>
    public void BeginEdit()
    {
        if (IsEditing || Workspace is not { } workspace || !IsAvailable() || !workspace.IsInActiveScope(this))
            return;
        _editor.Prepare();
        if (!_editor.IsEnabled || !_editor.IsFocusable || _editor.IsReadOnly)
            return;
        ResetText();
        SetNotify(ref _isEditing, true, EditingArgs);
        _bar.IsVisible = false;
        _editor.IsVisible = true;
        workspace.Focus(_editor);
        _editor.SelectAll();
    }

    /// <summary>
    /// Discards uncommitted text and restores the range bar.
    /// </summary>
    public void CancelEdit()
    {
        if (!IsEditing)
            return;
        ResetText();
        EndEdit(_editor.IsFocused);
    }

    /// <summary>
    /// Commits numeric text using the selected culture or a dot/comma decimal separator, without thousands separators.
    /// </summary>
    /// <returns>True when no edit is pending or a finite value is committed. False rejects invalid or read-only input.</returns>
    public bool CommitEdit()
    {
        if (!IsEditing)
            return true;
        if (_editor.IsReadOnly)
        {
            ResetText();
            return false;
        }
        if (_editor.Text == _initialDraft)
        {
            ResetText();
            return true;
        }
        var culture = System.Globalization.CultureInfo.GetCultureInfo(CultureName);
        bool parsed = float.TryParse(_editor.Text, System.Globalization.NumberStyles.Float, culture, out float value);
        if (!parsed)
            parsed = float.TryParse(_editor.Text.Replace(',', '.'), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out value);
        if (!parsed || !float.IsFinite(value))
        {
            _editor.HasError = true;
            return false;
        }

        float next = NormalizeValue(value);
        if (next != Value)
            Value = next;
        ResetText();
        return true;
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
            switch (entry.Key)
            {
                case nameof(NumberFormat):
                    if (_styleNumberFormat.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(NumberFormatArgs);
                    break;
                case nameof(CultureName):
                    if (_styleCultureName.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(CultureNameArgs);
                    break;
                case nameof(ButtonWidth):
                    if (_buttonWidth.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ButtonWidthArgs);
                    break;
                case nameof(Minimum):
                    if (_Minimum.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(MinimumArgs);
                    break;
                case nameof(Maximum):
                    if (_Maximum.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(MaximumArgs);
                    break;
                case nameof(Step):
                    if (_Step.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(StepArgs);
                    break;
                case nameof(Value):
                    if (_Value.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ValueArgs);
                    break;
            }
    }

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(NumberFormat):
                if (_styleNumberFormat.ClearLocal())
                    NotifyPropertyChanged(NumberFormatArgs);
                return;
            case nameof(CultureName):
                if (_styleCultureName.ClearLocal())
                    NotifyPropertyChanged(CultureNameArgs);
                return;
            case nameof(ButtonWidth):
                if (_buttonWidth.ClearLocal())
                    NotifyPropertyChanged(ButtonWidthArgs);
                break;
            case nameof(Minimum):
                if (_Minimum.ClearLocal())
                    NotifyPropertyChanged(MinimumArgs);
                break;
            case nameof(Maximum):
                if (_Maximum.ClearLocal())
                    NotifyPropertyChanged(MaximumArgs);
                break;
            case nameof(Step):
                if (_Step.ClearLocal())
                    NotifyPropertyChanged(StepArgs);
                break;
            case nameof(Value):
                if (_Value.ClearLocal())
                    NotifyPropertyChanged(ValueArgs);
                break;
            default:
                base.ResetStyleProperty(property);
                break;
        }
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        if (args.Input.Type == ControlInputEventType.KeyDown && args.Input.Key == Keys.Escape && IsEditing)
        {
            CancelEdit();
            args.Handled = true;
        }
        else if (args.Input.Type == ControlInputEventType.PointerWheel)
        {
            float previous = Value;
            if (args.Input.WheelDelta != 0)
                Change(Math.Sign(args.Input.WheelDelta));
            args.Handled = Value != previous;
        }
        else
            base.OnInput(context, args);
    }

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed)
    {
        base.OnUpdate(elapsed);
        Sync();
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        _decrease.Measure(context, available);
        _increase.Measure(context, available);
        _bar.Measure(context, available);
        _editor.Measure(context, available);
        return new Size2(160, MathF.Max(32, MathF.Max(_decrease.DesiredSize.Height, MathF.Max(_bar.DesiredSize.Height, _editor.DesiredSize.Height))));
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 b)
    {
        float arrow = MathF.Min(ButtonWidth, b.Width / 3);
        var center = new Bounds2(b.X + arrow, b.Y, MathF.Max(0, b.Width - 2 * arrow), b.Height);
        _decrease.Arrange(new Bounds2(b.X, b.Y, arrow, b.Height), true);
        _increase.Arrange(new Bounds2(b.Right - arrow, b.Y, arrow, b.Height), true);
        _bar.Arrange(center, true);
        _editor.Arrange(center, true);
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
        _styleNumberFormat.BeginStyle("0.###");
        _styleCultureName.BeginStyle(string.Empty);
        _buttonWidth.BeginStyle(28);
        _Minimum.BeginStyle(0);
        _Maximum.BeginStyle(100);
        _Step.BeginStyle(0);
        _Value.BeginStyle(0);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleNumberFormat.CommitStyle())
            NotifyPropertyChanged(NumberFormatArgs);
        if (_styleCultureName.CommitStyle())
            NotifyPropertyChanged(CultureNameArgs);
        if (_buttonWidth.CommitStyle())
            NotifyPropertyChanged(ButtonWidthArgs);
        if (_Minimum.CommitStyle())
            NotifyPropertyChanged(MinimumArgs);
        if (_Maximum.CommitStyle())
            NotifyPropertyChanged(MaximumArgs);
        if (_Step.CommitStyle())
            NotifyPropertyChanged(StepArgs);
        if (_Value.CommitStyle())
            NotifyPropertyChanged(ValueArgs);
    }

    /// <inheritdoc/>
    internal override void Prepare()
    {
        Sync();
        base.Prepare();
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(NumberFormat) => _styleNumberFormat.HasLocalValue,
        nameof(CultureName) => _styleCultureName.HasLocalValue,
        nameof(ButtonWidth) => _buttonWidth.HasLocalValue,
        nameof(Minimum) => _Minimum.HasLocalValue,
        nameof(Maximum) => _Maximum.HasLocalValue,
        nameof(Step) => _Step.HasLocalValue,
        nameof(Value) => _Value.HasLocalValue,
        _ => base.IsStyleLocal(property)
    };

    /// <summary>Restores bar mode after a commit or cancellation.</summary>
    /// <param name="focusBar">Whether keyboard focus returns to the available range bar.</param>
    private void EndEdit(bool focusBar)
    {
        SetNotify(ref _isEditing, false, EditingArgs);
        _editor.IsVisible = false;
        _bar.IsVisible = true;
        if (focusBar && Workspace is { } workspace && _bar.IsAvailable() && _bar.IsFocusable && workspace.IsInActiveScope(_bar))
            workspace.Focus(_bar);
    }

    /// <summary>Restores the latest committed numeric value and clears the text validation error.</summary>
    private void ResetText()
    {
        _editor.HasError = false;
        Sync(true, true);
        _initialDraft = _editor.Text;
    }

    /// <summary>Commits a pending draft and moves the value by one configured step.</summary>
    /// <param name="direction">Minus one decreases the value; plus one increases it.</param>
    private void Change(int direction)
    {
        if (IsEditing)
        {
            if (!CommitEdit())
                ResetText();
            EndEdit(_editor.IsFocused);
        }

        double change = Step > 0 ? Step : ((double)Maximum - Minimum) / 100;
        float next = NormalizeValue((float)Math.Clamp(Value + direction * change, Minimum, Maximum));
        if (next != Value)
            Value = next;
    }

    /// <summary>Resolves the effective value without creating a local style assignment.</summary>
    /// <param name="value">The requested value.</param>
    /// <returns>The clamped and step-aligned value.</returns>
    private float NormalizeValue(float value)
    {
        if (!float.IsFinite(value) || !float.IsFinite(Minimum) || !float.IsFinite(Maximum) || Maximum < Minimum || !float.IsFinite(Step) || Step < 0)
            throw new InvalidOperationException("Invalid value range.");
        return RangeControlBase.NormalizeValue(value, Minimum, Maximum, Step);
    }

    /// <summary>Synchronizes range state while preserving active drafts during external value updates.</summary>
    /// <param name="force">Whether committed numeric text needs refreshing outside active editing.</param>
    /// <param name="overwriteEdit">Whether an explicit commit or reset may replace the active draft.</param>
    private void Sync(bool force = false, bool overwriteEdit = false)
    {
        if (!float.IsFinite(ButtonWidth) || ButtonWidth <= 0)
            throw new InvalidOperationException("Invalid button width.");
        float value = Value;
        _syncing = true;
        try
        {
            _bar.NumberFormat = NumberFormat;
            _bar.CultureName = CultureName;
            _bar.Minimum = Minimum;
            _bar.Maximum = Maximum;
            _bar.Step = Step;
            _bar.SmallChange = Step > 0 ? Step : (float)(((double)Maximum - Minimum) / 100);
            _bar.LargeChange = (float)(((double)Maximum - Minimum) / 10);
            _bar.Value = value;
            if (_lastValue != Value)
            {
                _lastValue = Value;
                ValueChanged?.Invoke(this, EventArgs.Empty);
                force = true;
            }

            if (force && (!IsEditing || overwriteEdit))
                _editor.Text = Value.ToString("G", System.Globalization.CultureInfo.GetCultureInfo(CultureName));
        }
        finally
        {
            _syncing = false;
        }
    }
}
