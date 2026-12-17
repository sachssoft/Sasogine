using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics.Colors;
using Sachssoft.Engine.Input;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public sealed partial class ColorPlane
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(ColorPlane);

    /// <summary>Gets or sets the representation used by the plane and selected-channel strip.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The model is unsupported.</exception>
    [StyleProperty(Category = "Appearance")]
    public ColorPickerModel ColorModel
    {
        get => _styleColorModel.Value;
        set
        {
            if ((uint)value > (uint)ColorPickerModel.Oklab) throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleColorModel.SetLocal(value)) NotifyPropertyChanged(ColorModelChangedArgs);
            if (_componentModel != value) ReadColor(SelectedColor);
        }
    }

    /// <summary>Gets or sets the zero-based channel controlled by the vertical strip; alpha remains separate.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The index is outside zero through two.</exception>
    [StyleProperty(Category = "Behavior", Min = 0, Max = 2, Step = 1)]
    public int SelectedChannel
    {
        get => _styleSelectedChannel.Value;
        set
        {
            ValidateChannel(value);
            if (_styleSelectedChannel.SetLocal(value)) NotifyPropertyChanged(SelectedChannelChangedArgs);
        }
    }

    /// <summary>Gets or sets straight RGBA without discarding an unchanged pointer gesture's latent hue.</summary>
    [StyleProperty(Category = "Appearance")]
    public Color SelectedColor
    {
        get => ConfigSelectedColor;
        set
        {
            ConfigSelectedColor = value;
            bool changed = _observed != value;
            if (!changed && _componentModel == ColorModel) return;
            ReadColor(value);
            _observed = value;
            InvalidateVisual();
            if (changed) ColorChanged?.Invoke(this, EventArgs.Empty);
            CoordinatesChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Gets or sets straight RGBA for public assignments and the style pipeline.</summary>
    internal Color ConfigSelectedColor
    {
        get => _styleSelectedColor.Value;
        set
        {
            if (_styleSelectedColor.SetLocal(value)) NotifyPropertyChanged(SelectedColorChangedArgs);
        }
    }

    /// <summary>Gets the live normalized model coordinates, retaining components lost by an RGBA round trip.</summary>
    internal Vector4 ModelChannels => _components;

    /// <summary>Gets the two-channel area's local bounds.</summary>
    private Bounds2 Plane => new(Padding.Left, Padding.Top, MathF.Max(1, ContentBounds.Width - 30), MathF.Max(1, ContentBounds.Height - 30));

    /// <summary>Gets the selected-channel strip's local bounds.</summary>
    private Bounds2 ComponentStrip => new(Plane.Right + 8, Plane.Y, 16, Plane.Height);

    /// <summary>Gets the alpha strip's local bounds.</summary>
    private Bounds2 Alpha => new(Plane.X, Plane.Bottom + 8, Plane.Width, 16);

    /// <summary>Gets the horizontal plane channel.</summary>
    private int HorizontalChannel => SelectedChannel == 0 ? 1 : 0;

    /// <summary>Gets the vertical plane channel.</summary>
    private int VerticalChannel => SelectedChannel == 2 ? 1 : 2;
}
