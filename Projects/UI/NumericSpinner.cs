using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System;
using System.Globalization;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// Decimal input with validated text, bounded values and repeating increment/decrement buttons.
/// </summary>
public partial class NumericSpinner : ContainerControl
{
    /// <summary>Identifies changes to CultureName.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs CultureNameChangedArgs = new(nameof(CultureName));

    /// <summary>Identifies changes to DecimalPlaces.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs DecimalPlacesChangedArgs = new(nameof(DecimalPlaces));

    /// <summary>Identifies changes to Increment.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs IncrementChangedArgs = new(nameof(Increment));

    /// <summary>Identifies changes to IsReadOnly.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs IsReadOnlyChangedArgs = new(nameof(IsReadOnly));

    /// <summary>Identifies changes to Maximum.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MaximumChangedArgs = new(nameof(Maximum));

    /// <summary>Identifies changes to Minimum.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MinimumChangedArgs = new(nameof(Minimum));

    /// <summary>Identifies changes to <see cref="NumberFormat"/>.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs NumberFormatArgs = new(nameof(NumberFormat));

    /// <summary>Identifies changes to RepeatDelay.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs RepeatDelayChangedArgs = new(nameof(RepeatDelay));

    /// <summary>Identifies changes to RepeatInterval.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs RepeatIntervalChangedArgs = new(nameof(RepeatInterval));

    // Preserve the existing child-construction order.

    /// <summary>Identifies changes to Value.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ValueChangedArgs = new(nameof(Value));
    /// <summary>Owns the text editor used for decimal input.</summary>
    private readonly TextBox _editor = new()
    {
        StyleId = "NumericSpinner.Editor"
    };

    /// <summary>Owns the repeat button that increases the decimal value.</summary>
    private readonly RepeatButton _increase = new()
    {
        StyleId = "NumericSpinner.Arrow"
    };

    /// <summary>Owns the repeat button that decreases the decimal value.</summary>
    private readonly RepeatButton _decrease = new()
    {
        StyleId = "NumericSpinner.Arrow"
    };

    /// <summary>Tracks the last synchronized decimal value.</summary>
    private ChangeTracker<decimal> _value;

    /// <summary>Tracks changes to the configured decimal precision.</summary>
    private ChangeTracker<int> _places;

    /// <summary>Tracks changes to the culture used for numeric formatting.</summary>
    private ChangeTracker<string> _culture;

    /// <summary>Stores the styled or locally assigned is read only.</summary>
    private StyleProperty<bool> _styleIsReadOnly = new(false);

    /// <summary>Stores the styled or locally assigned numeric increment.</summary>
    private StyleProperty<decimal> _styleIncrement = new(1m);

    /// <summary>Stores the styled or locally assigned numeric maximum.</summary>
    private StyleProperty<decimal> _styleMaximum = new(100m);

    /// <summary>Stores the styled or locally assigned numeric minimum.</summary>
    private StyleProperty<decimal> _styleMinimum = new(0m);

    /// <summary>Stores the styled or locally assigned numeric value.</summary>
    private StyleProperty<decimal> _styleValue = new(0m);

    /// <summary>Stores the styled or locally assigned repeat delay.</summary>
    private StyleProperty<float> _styleRepeatDelay = new(0.4f);

    /// <summary>Stores the styled or locally assigned repeat interval.</summary>
    private StyleProperty<float> _styleRepeatInterval = new(0.075f);

    /// <summary>Stores the styled or locally assigned decimal places.</summary>
    private StyleProperty<int> _styleDecimalPlaces = new(0);

    /// <summary>Stores the styled or locally assigned culture name.</summary>
    private StyleProperty<string> _styleCultureName = new(string.Empty);

    /// <summary>Stores the style value and local override for <see cref="NumberFormat"/>.</summary>
    private StyleProperty<string> _styleNumberFormat = new(string.Empty);

    /// <summary>Indicates that the text editor has an uncommitted draft.</summary>
    private bool _dirty;

    /// <summary>Indicates that the editor is synchronizing its display from the committed value.</summary>
    private bool _syncing;

    /// <summary>Stores whether the cached text is the editable representation.</summary>
    private bool _textFocused;

    /// <summary>Stores the value of the cached editor text.</summary>
    private decimal? _textValue;

    /// <summary>Stores the precision used by the cached editor text.</summary>
    private int _textPlaces = -1;

    /// <summary>Stores the culture of the cached editor text.</summary>
    private string? _textCulture;

    /// <summary>Stores the requested format of the cached editor text.</summary>
    private string? _textFormat;

    /// <summary>
    /// Occurs after the decimal value changes.
    /// </summary>
    public event EventHandler? ValueChanged;

    /// <summary>
    /// Creates a number spinner.
    /// </summary>
    public NumericSpinner() : base()
    {
        _increase.Content = new ControlGlyph(ControlGlyphKind.Up);
        _decrease.Content = new ControlGlyph(ControlGlyphKind.Down);
        base.Add(_editor);
        base.Add(_increase);
        base.Add(_decrease);
        _increase.Command = new Command(_ => Change(1), _ => !ConfigIsReadOnly && Value < Maximum);
        _decrease.Command = new Command(_ => Change(-1), _ => !ConfigIsReadOnly && Value > Minimum);
        _editor.Submitted += (_, _) => CommitEdit();
        _editor.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName != nameof(IsFocused))
                return;
            if (!_editor.IsFocused)
                CommitEdit();
            SyncText();
        };
        _editor.TextChanged += (_, _) =>
        {
            if (!_syncing)
            {
                _dirty = true;
                _editor.HasError = !TryRead(out _);
            }
        };
    }

    /// <summary>Validates the decimal range, increment and precision.</summary>
    private void Validate()
    {
        if (Minimum > Maximum || Increment <= 0 || ConfigDecimalPlaces < 0 || ConfigDecimalPlaces > 28)
            throw new InvalidOperationException("Invalid decimal spinner range or precision.");
    }

    /// <summary>Rounds and clamps a value using the current decimal range and precision.</summary>
    /// <param name="value">The requested decimal value.</param>
    /// <returns>The effective decimal value.</returns>
    /// <exception cref="InvalidOperationException">The configured range, increment or precision is invalid.</exception>
    private decimal NormalizeValue(decimal value)
    {
        Validate();
        return Math.Clamp(decimal.Round(value, ConfigDecimalPlaces, MidpointRounding.AwayFromZero), Minimum, Maximum);
    }

    /// <summary>Assigns a normalized local value and synchronizes its display and notifications.</summary>
    /// <param name="value">The requested decimal value.</param>
    private void SetValue(decimal value)
    {
        decimal next = NormalizeValue(value);
        ConfigValue = next;
        SynchronizeValue(next);
    }

    /// <summary>Synchronizes the effective value without creating a local style override.</summary>
    /// <param name="value">The normalized effective value.</param>
    private void SynchronizeValue(decimal value)
    {
        bool changed = _value.WasEnsured && _value.NewValue != value;
        _value.EnsureChange(value);
        SyncText();
        if (changed)
            ValueChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Refreshes the cached label or plain editable number without replacing pending input.</summary>
    /// <param name="force">Whether pending text and the current formatting cache may be replaced.</param>
    private void SyncText(bool force = false)
    {
        if (_dirty && !force)
            return;
        if (!force && _textValue == Value && _textFormat == NumberFormat &&
            _textCulture == CultureName && _textFocused == _editor.IsFocused && _textPlaces == DecimalPlaces)
            return;
        string format = _editor.IsFocused ? "G29" : NumberFormat.Length == 0 ? "F" + ConfigDecimalPlaces : NumberFormat;
        string text = Value.ToString(format, Culture);
        _textValue = Value;
        _textFormat = NumberFormat;
        _textFocused = _editor.IsFocused;
        _textPlaces = DecimalPlaces;
        _textCulture = CultureName;
        _syncing = true;
        try
        {
            _editor.Text = text;
            _editor.HasError = false;
        }
        finally
        {
            _syncing = false;
        }
    }

    /// <summary>Attempts to parse the current text draft and checks that its value is within the configured range.</summary>
    /// <param name="value">The parsed decimal value, when successful.</param>
    /// <returns>Whether the text represents a number within the configured bounds.</returns>
    private bool TryRead(out decimal value) => decimal.TryParse(_editor.Text, NumberStyles.Float | NumberStyles.AllowThousands, Culture, out value) && value >= Minimum && value <= Maximum;

    /// <summary>
    /// Validates and commits typed text, preserving invalid text and the old value.
    /// </summary>
    /// <returns>Whether the current draft was accepted and committed.</returns>
    public bool CommitEdit()
    {
        if (!_dirty)
        {
            SyncText();
            return true;
        }
        Validate();
        if (!TryRead(out decimal value))
        {
            _editor.HasError = true;
            return false;
        }

        SetValue(value);
        _dirty = false;
        SyncText(true);

        return true;
    }

    /// <summary>Adjusts the number by one configured increment in the requested direction.</summary>
    /// <param name="direction">The signed direction of the increment.</param>
    private void Change(int direction)
    {
        if (ConfigIsReadOnly)
            return;
        _dirty = false;
        decimal next;
        try
        {
            next = checked(Value + (direction > 0 ? Increment : -Increment));
        }
        catch (OverflowException)
        {
            next = direction > 0 ? Maximum : Minimum;
        }

        SetValue(next);
        SyncText(true);
    }

    /// <inheritdoc/>
    internal override void Prepare()
    {
        base.Prepare();
        Validate();
        _culture.EnsureChange(ConfigCultureName);
        _places.EnsureChange(ConfigDecimalPlaces);
        if (_styleValue.HasLocalValue)
            SetValue(ConfigValue);
        else
            SynchronizeValue(Value);
        _editor.IsReadOnly = ConfigIsReadOnly;
        _increase.RepeatDelay = _decrease.RepeatDelay = ConfigRepeatDelay;
        _increase.RepeatInterval = _decrease.RepeatInterval = ConfigRepeatInterval;
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        _editor.Measure(context, available);
        _increase.Measure(context, available);
        _decrease.Measure(context, available);
        return new Size2(MathF.Min(160, available.Width), MathF.Min(36, available.Height));
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 b)
    {
        float w = MathF.Min(28, b.Width);
        _editor.Arrange(new Bounds2(b.X, b.Y, MathF.Max(0, b.Width - w), b.Height), true);
        _increase.Arrange(new Bounds2(b.Right - w, b.Y, w, b.Height / 2), true);
        _decrease.Arrange(new Bounds2(b.Right - w, b.Y + b.Height / 2, w, b.Height / 2), true);
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var e = args.Input;
        if (e.Type == ControlInputEventType.KeyDown && e.Key is Keys.Up or Keys.Down)
        {
            if (!_editor.IsReadOnly)
                Change(e.Key == Keys.Up ? 1 : -1);
            args.Handled = true;
        }
        else if (e.Type == ControlInputEventType.KeyDown && e.Key == Keys.Escape)
        {
            _dirty = false;
            SyncText(true);

            args.Handled = true;
        }
    }

    /// <inheritdoc/>
    protected override void OnUpdate(TimeSpan elapsed)
    {
        SyncText();
    }

    /// <summary>
    /// Applies this control's explicit style values without replacing local assignments.
    /// </summary>
    /// <param name="style">The explicit style values to apply.</param>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(NumberFormat):
                    if (_styleNumberFormat.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(NumberFormatArgs);
                    break;
                case nameof(IsReadOnly):
                    if (_styleIsReadOnly.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(IsReadOnlyChangedArgs);
                    break;
                case nameof(RepeatDelay):
                    if (_styleRepeatDelay.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(RepeatDelayChangedArgs);
                    break;
                case nameof(RepeatInterval):
                    if (_styleRepeatInterval.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(RepeatIntervalChangedArgs);
                    break;
                case nameof(Minimum):
                    if (_styleMinimum.Apply(Converters.Convert<decimal>("Decimal", entry.Value)))
                        NotifyPropertyChanged(MinimumChangedArgs);
                    break;
                case nameof(Maximum):
                    if (_styleMaximum.Apply(Converters.Convert<decimal>("Decimal", entry.Value)))
                        NotifyPropertyChanged(MaximumChangedArgs);
                    break;
                case nameof(Value):
                    if (_styleValue.Apply(Converters.Convert<decimal>("Decimal", entry.Value)))
                        NotifyPropertyChanged(ValueChangedArgs);
                    break;
                case nameof(Increment):
                    if (_styleIncrement.Apply(Converters.Convert<decimal>("Decimal", entry.Value)))
                        NotifyPropertyChanged(IncrementChangedArgs);
                    break;
                case nameof(DecimalPlaces):
                    if (_styleDecimalPlaces.Apply(Converters.Convert<int>("Int32", entry.Value)))
                        NotifyPropertyChanged(DecimalPlacesChangedArgs);
                    break;
                case nameof(CultureName):
                    if (_styleCultureName.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(CultureNameChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(NumberFormat):
                return _styleNumberFormat.HasLocalValue;
            case nameof(IsReadOnly):
                return _styleIsReadOnly.HasLocalValue;
            case nameof(RepeatDelay):
                return _styleRepeatDelay.HasLocalValue;
            case nameof(RepeatInterval):
                return _styleRepeatInterval.HasLocalValue;
            case nameof(Minimum):
                return _styleMinimum.HasLocalValue;
            case nameof(Maximum):
                return _styleMaximum.HasLocalValue;
            case nameof(Value):
                return _styleValue.HasLocalValue;
            case nameof(Increment):
                return _styleIncrement.HasLocalValue;
            case nameof(DecimalPlaces):
                return _styleDecimalPlaces.HasLocalValue;
            case nameof(CultureName):
                return _styleCultureName.HasLocalValue;
            default:
                return base.IsStyleLocal(property);
        }
    }

    /// <summary>
    /// Removes a local override and restores the current style value.
    /// </summary>
    /// <param name="property">The name of the style property whose local assignment is removed.</param>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(NumberFormat):
                if (_styleNumberFormat.ClearLocal())
                    NotifyPropertyChanged(NumberFormatArgs);
                return;
            case nameof(IsReadOnly):
                if (_styleIsReadOnly.ClearLocal())
                    NotifyPropertyChanged(IsReadOnlyChangedArgs);
                return;
            case nameof(RepeatDelay):
                if (_styleRepeatDelay.ClearLocal())
                    NotifyPropertyChanged(RepeatDelayChangedArgs);
                return;
            case nameof(RepeatInterval):
                if (_styleRepeatInterval.ClearLocal())
                    NotifyPropertyChanged(RepeatIntervalChangedArgs);
                return;
            case nameof(Minimum):
                if (_styleMinimum.ClearLocal())
                    NotifyPropertyChanged(MinimumChangedArgs);
                return;
            case nameof(Maximum):
                if (_styleMaximum.ClearLocal())
                    NotifyPropertyChanged(MaximumChangedArgs);
                return;
            case nameof(Value):
                if (_styleValue.ClearLocal())
                    NotifyPropertyChanged(ValueChangedArgs);
                return;
            case nameof(Increment):
                if (_styleIncrement.ClearLocal())
                    NotifyPropertyChanged(IncrementChangedArgs);
                return;
            case nameof(DecimalPlaces):
                if (_styleDecimalPlaces.ClearLocal())
                    NotifyPropertyChanged(DecimalPlacesChangedArgs);
                return;
            case nameof(CultureName):
                if (_styleCultureName.ClearLocal())
                    NotifyPropertyChanged(CultureNameChangedArgs);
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
        _styleNumberFormat.BeginStyle(string.Empty);
        if (_styleIsReadOnly.BeginStyle(false))
            NotifyPropertyChanged(IsReadOnlyChangedArgs);
        if (_styleRepeatDelay.BeginStyle(0.4f))
            NotifyPropertyChanged(RepeatDelayChangedArgs);
        if (_styleRepeatInterval.BeginStyle(0.075f))
            NotifyPropertyChanged(RepeatIntervalChangedArgs);
        if (_styleMinimum.BeginStyle(0m))
            NotifyPropertyChanged(MinimumChangedArgs);
        if (_styleMaximum.BeginStyle(100m))
            NotifyPropertyChanged(MaximumChangedArgs);
        if (_styleValue.BeginStyle(0m))
            NotifyPropertyChanged(ValueChangedArgs);
        if (_styleIncrement.BeginStyle(1m))
            NotifyPropertyChanged(IncrementChangedArgs);
        if (_styleDecimalPlaces.BeginStyle(0))
            NotifyPropertyChanged(DecimalPlacesChangedArgs);
        if (_styleCultureName.BeginStyle(string.Empty))
            NotifyPropertyChanged(CultureNameChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleNumberFormat.CommitStyle())
            NotifyPropertyChanged(NumberFormatArgs);
        if (_styleIsReadOnly.CommitStyle())
            NotifyPropertyChanged(IsReadOnlyChangedArgs);
        if (_styleRepeatDelay.CommitStyle())
            NotifyPropertyChanged(RepeatDelayChangedArgs);
        if (_styleRepeatInterval.CommitStyle())
            NotifyPropertyChanged(RepeatIntervalChangedArgs);
        if (_styleMinimum.CommitStyle())
            NotifyPropertyChanged(MinimumChangedArgs);
        if (_styleMaximum.CommitStyle())
            NotifyPropertyChanged(MaximumChangedArgs);
        if (_styleValue.CommitStyle())
            NotifyPropertyChanged(ValueChangedArgs);
        if (_styleIncrement.CommitStyle())
            NotifyPropertyChanged(IncrementChangedArgs);
        if (_styleDecimalPlaces.CommitStyle())
            NotifyPropertyChanged(DecimalPlacesChangedArgs);
        if (_styleCultureName.CommitStyle())
            NotifyPropertyChanged(CultureNameChangedArgs);
    }
}
