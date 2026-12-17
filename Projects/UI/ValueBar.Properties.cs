using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;

namespace Sachssoft.Engine.Controls;

public partial class ValueBar
{
    /// <summary>
    /// Gets whether the current pointer gesture exceeded the drag threshold.
    /// </summary>
    public bool IsDragging
    {
        get => _isDragging;
        private set => SetNotify(ref _isDragging, value, DraggingArgs);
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
    /// Gets or sets the numeric culture name. An empty name selects the invariant culture.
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
    protected override string DefaultStyleName => "ValueBar";

    /// <summary>
    /// Gets the draggable thumb in root-logical coordinates.
    /// </summary>
    public Bounds2 ThumbBounds
    {
        get
        {
            Bounds2 b = ContentBounds;
            float width = MathF.Min(ThumbWidth, b.Width);
            return new Bounds2(b.X + MathF.Max(0, b.Width - width) * Fraction, b.Y + 3, width, MathF.Max(0, b.Height - 6));
        }
    }

    /// <summary>
    /// Gets or sets the nonnegative pointer movement threshold in logical UI units before a drag begins; defaults to 4.
    /// </summary>
    [StyleProperty(Category = "Interaction", Min = 0, Step = 1, Unit = "px")]
    public float DragThreshold
    {
        get => _DragThreshold.Value;
        set
        {
            if (_DragThreshold.SetLocal(value))
                NotifyPropertyChanged(DragThresholdArgs);
        }
    }

    /// <summary>
    /// Gets or sets the positive width of the draggable thumb in logical UI units; defaults to 18.
    /// </summary>
    [StyleProperty(Category = "Layout", Step = 1, Unit = "px")]
    public float ThumbWidth
    {
        get => _ThumbWidth.Value;
        set
        {
            if (_ThumbWidth.SetLocal(value))
                NotifyPropertyChanged(ThumbWidthArgs);
        }
    }
}
