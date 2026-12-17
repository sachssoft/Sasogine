using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Input;
using System;

namespace Sachssoft.Engine.Controls;

public sealed partial class Slider
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "Slider";

    /// <summary>Gets the configured thumb size along the slider orientation.</summary>
    private float ThumbExtent => Orientation == Orientation.Horizontal ? ConfigThumbSize.Width : ConfigThumbSize.Height;

    /// <summary>
    /// Gets the current thumb bounds in workspace coordinates.
    /// </summary>
    public Bounds2 ThumbBounds
    {
        get
        {
            Size2 size = ConfigThumbSize;
            Bounds2 b = ContentBounds;
            return Orientation == Orientation.Horizontal ? new Bounds2(b.X + MathF.Max(0, b.Width - size.Width) * Fraction, b.Y + (b.Height - size.Height) / 2, size.Width, size.Height) : new Bounds2(b.X + (b.Width - size.Width) / 2, b.Y + MathF.Max(0, b.Height - size.Height) * (1 - Fraction), size.Width, size.Height);
        }
    }

    /// <summary>Gets or sets the track thickness stored in the style property.</summary>
    internal float ConfigTrackThickness
    {
        get => _styleTrackThickness.Value;
        set
        {
            if (_styleTrackThickness.SetLocal(value))
                NotifyPropertyChanged(TrackThicknessChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the thickness of the slider track in logical UI units; defaults to 8.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float TrackThickness
    {
        get => ConfigTrackThickness;
        set => ConfigTrackThickness = value;
    }

    /// <summary>Gets or sets the thumb dimensions stored in the style property.</summary>
    internal Size2 ConfigThumbSize
    {
        get => _styleThumbSize.Value;
        set
        {
            if (_styleThumbSize.SetLocal(value))
                NotifyPropertyChanged(ThumbSizeChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the slider thumb width and height in logical UI units; both default to 24.
    /// </summary>
    [StyleProperty(Category = "Layout", Unit = "px")]
    public Size2 ThumbSize
    {
        get => ConfigThumbSize;
        set => ConfigThumbSize = value;
    }
}
