using Sachssoft.Engine;
using Sachssoft.Engine.Controls.Styling;
using System;
using System.ComponentModel;
using DisplayPlacement = Sachssoft.Engine.Placement;

namespace Sachssoft.Engine.Controls;

public partial class IconValueDisplay
{
    /// <summary>Gets or sets icon content. A control is presented directly; other objects use ToString. Null removes the icon.</summary>
    /// <remarks>Reassign a mutable object to refresh its text. Invalid ownership or conversion preserves the previous content.</remarks>
    public object? Icon
    {
        get => _iconHost.Content;
        set
        {
            VerifyTreeMutation();
            object? previous = Icon;
            Control? presenter = IconPresenter;
            _iconHost.Content = value;
            if (!ReferenceEquals(previous, value))
                NotifyPropertyChanged(IconArgs);
            if (!ReferenceEquals(presenter, IconPresenter))
                NotifyPropertyChanged(IconPresenterArgs);
        }
    }

    /// <summary>Gets or sets the displayed source value. Controls are presented directly; null removes the value.</summary>
    /// <remarks>The source object is retained separately from its formatted text. Reassign a mutable object to refresh it.
    /// Invalid ownership or conversion preserves the previous value and presenter.</remarks>
    public object? Value
    {
        get => _value;
        set
        {
            VerifyTreeMutation();
            Control? presenter = ValuePresenter;
            object? content = FormatValue(value, ValueFormat, ValueFormatProvider);
            _valueHost.Content = content;
            bool changed = !ReferenceEquals(_value, value);
            _value = value;
            _formatDirty = false;
            if (changed)
                NotifyPropertyChanged(ValueArgs);
            if (!ReferenceEquals(presenter, ValuePresenter))
                NotifyPropertyChanged(ValuePresenterArgs);
        }
    }

    /// <summary>Gets the actual icon control, or null when no icon content is assigned.</summary>
    public Control? IconPresenter => _iconHost.ContentPresenter;

    /// <summary>Gets the actual value control, or null when no value is assigned.</summary>
    public Control? ValuePresenter => _valueHost.ContentPresenter;

    /// <summary>Gets or sets the icon edge relative to the value. The default is Left; Top and Bottom select a vertical layout.</summary>
    [StyleProperty(Category = "Layout")]
    public Placement IconPlacement
    {
        get => _placement.Value;
        set
        {
            VerifyTreeMutation();
            ValidatePlacement(value);
            if (_placement.SetLocal(value))
                NotifyPropertyChanged(PlacementArgs);
        }
    }

    /// <summary>Gets or sets the nonnegative logical gap. The gap is used only when both presenters are visible. Defaults to 8.</summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float Spacing
    {
        get => _spacing.Value;
        set
        {
            VerifyTreeMutation();
            ValidateSpacing(value);
            if (_spacing.SetLocal(value))
                NotifyPropertyChanged(SpacingArgs);
        }
    }

    /// <summary>Gets or sets the IFormattable format string, such as N0 or mm\:ss. Empty uses the object's text representation.</summary>
    /// <remarks>Formatting applies to data values; explicit controls and objects without IFormattable ignore this format.</remarks>
    [StyleProperty(Category = "Typography")]
    public string ValueFormat
    {
        get => _valueFormat.Value;
        set
        {
            VerifyTreeMutation();
            ArgumentNullException.ThrowIfNull(value);
            var candidate = _valueFormat;
            bool changed = candidate.SetLocal(value);
            if (changed)
                SetFormattedContent(FormatValue(_value, value, ValueFormatProvider));
            _valueFormat = candidate;
            if (changed)
                NotifyPropertyChanged(FormatArgs);
            _formatDirty = false;
        }
    }

    /// <summary>Gets or sets the provider for formatted values. Null uses the current culture when the value is converted.</summary>
    /// <remarks>Changing ambient culture is not polled. Reassign Value or the provider to refresh existing text.</remarks>
    public IFormatProvider? ValueFormatProvider
    {
        get => _valueFormatProvider;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(_valueFormatProvider, value))
                return;
            SetFormattedContent(FormatValue(_value, ValueFormat, value));
            _valueFormatProvider = value;
            NotifyPropertyChanged(FormatProviderArgs);
            _formatDirty = false;
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "IconValueDisplay";

    /// <summary>Gets or sets whether the shared background, border and focus decoration surround the icon and value. Defaults to true.</summary>
    /// <remarks>False hides only the display's own decoration. Styles still determine spacing, padding, fonts and formatting;
    /// explicitly supplied child controls retain their own appearance.</remarks>
    [StyleProperty(Category = "Appearance")]
    public bool UseStyle
    {
        get => _useStyle.Value;
        set
        {
            VerifyTreeMutation();
            if (_useStyle.SetLocal(value))
                NotifyPropertyChanged(UseStyleArgs);
        }
    }

    /// <inheritdoc/>
    protected override bool DrawsDecoration => UseStyle;

    /// <summary>Gets whether the icon and value use a horizontal main axis.</summary>
    private bool Horizontal => IconPlacement is DisplayPlacement.Left or DisplayPlacement.Right;

    /// <summary>Gets whether icon content currently participates in layout.</summary>
    private bool HasIcon => IconPresenter?.IsVisible == true;

    /// <summary>Gets whether value content currently participates in layout.</summary>
    private bool HasValue => ValuePresenter?.IsVisible == true;
}
