namespace Sachssoft.Engine.Controls;

/// <summary>
/// Provides a common nullable checked state, activation, styled values and state-change notifications.
/// </summary>
public abstract partial class ToggleButtonBase : ButtonBase
{
    /// <summary>Identifies changes to IsChecked.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs IsCheckedChangedArgs = new(nameof(IsChecked));

    /// <summary>Stores the styled or locally assigned checked state, including the mixed state.</summary>
    private StyleProperty<bool?> _styleIsChecked = new(false);

    /// <summary>
    /// Occurs when the checked state changes through <see cref="SetChecked"/>.
    /// </summary>
    /// <remarks>
    /// This event is raised after <see cref="OnCheckedChanged"/>
    /// and before the Clicked event during normal activation.
    /// </remarks>
    public event EventHandler? CheckedChanged;

    /// <summary>Initializes the shared checkable button state.</summary>
    protected ToggleButtonBase()
    {
    }

    /// <summary>
    /// Gets or sets whether the button is checked.
    /// </summary>
    /// <remarks>
    /// Setting this property updates the checked state and raises
    /// <see cref="CheckedChanged"/> when the state changes.
    /// A null value represents an indeterminate state.
    /// </remarks>
    [StyleProperty(Category = "Interaction")]
    public bool? IsChecked
    {
        get => ConfigIsChecked;
        set => SetChecked(value);
    }

    /// <summary>
    /// Gets the visual state identifier combining the selection
    /// state with the current interaction state.
    /// </summary>
    /// <remarks>
    /// Selection states are Checked, Unchecked, and Mixed.
    /// Interaction states are Normal, Hover, Pressed, and Disabled.
    /// </remarks>
    protected string SelectionState =>
        (ConfigIsChecked is null ? "Mixed" : IsChecked == true ? "Checked" : "Unchecked") + "." +
        (!IsAvailable() ? "Disabled" : IsHeld ? "Pressed" : IsPointerOver ? "Hover" : "Normal");

    /// <summary>Gets or locally assigns the nullable checked state and reports effective changes.</summary>
    internal bool? ConfigIsChecked
    {
        get => _styleIsChecked.Value;
        set
        {
            if (_styleIsChecked.SetLocal(value))
                NotifyPropertyChanged(IsCheckedChangedArgs);
        }
    }

    /// <summary>
    /// Updates the checked state and notifies listeners when it changes.
    /// </summary>
    /// <param name="value">
    /// The new checked state, or <see langword="null"/> for a mixed state.
    /// </param>
    /// <remarks>
    /// Invokes <see cref="OnCheckedChanged"/> and raises
    /// <see cref="CheckedChanged"/> only when the value changes.
    /// </remarks>
    protected void SetChecked(bool? value)
    {
        bool? previous = ConfigIsChecked;
        ConfigIsChecked = value;

        if (previous != value)
        {
            OnCheckedChanged();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Called after the checked state has changed.
    /// </summary>
    /// <remarks>
    /// Derived controls can override this method to implement
    /// additional behavior when the checked state changes.
    /// </remarks>
    protected virtual void OnCheckedChanged()
    {
    }

    /// <summary>Changes the checked state when the button is activated.</summary>
    protected abstract void ChangeCheckedState();

    /// <inheritdoc/>
    protected override void OnClick()
    {
        if (!CanExecute)
            return;

        ChangeCheckedState();
        base.OnClick();
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        if (!context.DrawSkinPart(this, "Background", LocalBounds, SelectionState))
            context.FillRectangle(LocalBounds, IsChecked == true ? PressedBackground : Background);
    }

    /// <summary>
    /// Applies the control's explicit style values without replacing
    /// locally assigned property values.
    /// </summary>
    /// <param name="style">The style containing the values to apply.</param>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);

        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(IsChecked):
                    if (_styleIsChecked.Apply(Converters.Convert<bool?>("NullableBoolean", entry.Value)))
                        NotifyPropertyChanged(IsCheckedChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        return property switch
        {
            nameof(IsChecked) => _styleIsChecked.HasLocalValue,
            _ => base.IsStyleLocal(property)
        };
    }

    /// <summary>
    /// Removes a local property override and restores its current style value.
    /// </summary>
    /// <param name="property">The name of the property to reset.</param>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(IsChecked):
                if (_styleIsChecked.ClearLocal())
                    NotifyPropertyChanged(IsCheckedChangedArgs);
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

        if (_styleIsChecked.BeginStyle(false))
            NotifyPropertyChanged(IsCheckedChangedArgs);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();

        if (_styleIsChecked.CommitStyle())
            NotifyPropertyChanged(IsCheckedChangedArgs);
    }

    /// <summary>Measures content and a leading selection glyph inside the available space.</summary>
    /// <param name="context">The layout context used to measure the content.</param>
    /// <param name="available">The available logical size.</param>
    /// <param name="glyph">The glyph's desired size.</param>
    /// <param name="spacing">The gap between a glyph and present content.</param>
    /// <returns>The combined desired size of the glyph and content.</returns>
    protected Size2 MeasureSelectionGlyph(ControlLayoutContext context, Size2 available, Size2 glyph, float spacing)
    {
        Size2 text = base.MeasureOverride(context, available);
        return new Size2(glyph.Width + (ContentPresenter is not null ? spacing + text.Width : 0), MathF.Max(glyph.Height, text.Height));
    }

    /// <summary>Arranges content next to the leading selection glyph.</summary>
    /// <param name="bounds">The absolute logical content bounds.</param>
    /// <param name="glyph">The glyph's desired size.</param>
    /// <param name="spacing">The gap between a glyph and present content.</param>
    protected void ArrangeSelectionGlyph(Bounds2 bounds, Size2 glyph, float spacing)
    {
        float offset = glyph.Width + (ContentPresenter is not null ? spacing : 0);
        base.ArrangeOverride(new Bounds2(bounds.X + offset, bounds.Y, MathF.Max(0, bounds.Width - offset), bounds.Height));
    }

    /// <summary>Draws the styled selection glyph, falling back to a check or mixed mark.</summary>
    /// <param name="context">The current control draw context.</param>
    /// <param name="glyph">The logical size of the selection glyph.</param>
    protected void DrawSelectionGlyph(ControlDrawContext context, Size2 glyph)
    {
        float y = (Bounds.Height - glyph.Height) / 2;
        var box = new Bounds2(Padding.Left, y, glyph.Width, glyph.Height);
        if (!context.DrawSkinPart(this, "Glyph", box, SelectionState))
        {
            context.FillRectangle(box, IsChecked == true ? PressedBackground : Background);
            context.StrokeRectangle(box, Foreground, 1);
            if (IsChecked.HasValue && IsChecked.Value)
                context.DrawText(GetFont(context), "✓", new Vector2(box.X + 3, box.Y), Foreground);
            else if (!IsChecked.HasValue)
                context.FillRectangle(new Bounds2(box.X + 5, box.Y + glyph.Height / 2, glyph.Width - 10, 2), Foreground);
        }
    }
}
