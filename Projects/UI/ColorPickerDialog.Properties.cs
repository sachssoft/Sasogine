using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace Sachssoft.Engine.Controls;

public sealed partial class ColorPickerDialog
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(ColorPickerDialog);

    /// <summary>
    /// Gets or sets the selected color. Components use the engine's straight RGBA representation.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Color SelectedColor
    {
        get
        {
            return ConfigSelectedColor;
        }

        set
        {
            ConfigSelectedColor = value;
            ApplyColor();
        }
    }

    /// <summary>
    /// Gets or sets the active numeric color representation.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public ColorPickerModel ColorModel
    {
        get => ConfigColorModel;
        set
        {
            ConfigColorModel = value;
            SynchronizeModel();
        }
    }

    /// <summary>Gets or sets the zero-based model channel controlled by the vertical strip; the other two form the plane.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The channel is outside zero through two.</exception>
    [StyleProperty(Category = "Behavior", Min = 0, Max = 2, Step = 1)]
    public int SelectedChannel
    {
        get => _styleSelectedChannel.Value;
        set
        {
            if ((uint)value > 2) throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleSelectedChannel.SetLocal(value)) NotifyPropertyChanged(SelectedChannelChangedArgs);
            SynchronizePlane();
        }
    }

    /// <summary>
    /// Gets the render-target pipette button; enabled when a source is available.
    /// </summary>
    public Button PickButton => _pickButton;

    /// <summary>Gets the confirmation button for individual content, style and size customization.</summary>
    public Button ConfirmButton => _ok;

    /// <summary>Gets the cancellation button for individual content, style and size customization.</summary>
    public Button CancelButton => _cancel;

    /// <summary>
    /// Gets or sets an optional source overriding the workspace source.
    /// </summary>
    public IColorPickSource? PickSource
    {
        get;
        set;
    }

    /// <summary>
    /// Gets the active model selector.
    /// </summary>
    public ComboBox ModelSelector => _models;

    /// <summary>
    /// Gets the four editors for the selected model.
    /// </summary>
    public IReadOnlyList<TextBox> ChannelInputs => _channelView;

    /// <summary>
    /// Gets model-specific channel labels.
    /// </summary>
    public IReadOnlyList<string> ChannelLabels => _labelView;

    /// <summary>
    /// Gets the RGBA hexadecimal editor.
    /// </summary>
    public TextBox HexInput => _hex;

    /// <summary>
    /// Gets the interactive plane for the currently selected color model and channel.
    /// </summary>
    public ColorPlane ColorEditor => _plane;

    /// <summary>Gets or sets straight RGBA for the public property and style pipeline.</summary>
    internal Color ConfigSelectedColor
    {
        get => _styleSelectedColor.Value;
        set
        {
            if (_styleSelectedColor.SetLocal(value))
                NotifyPropertyChanged(SelectedColorChangedArgs);
        }
    }

    /// <summary>Gets or sets the representation used by the public property and style pipeline.</summary>
    internal ColorPickerModel ConfigColorModel
    {
        get => _styleColorModel.Value;
        set
        {
            if (_styleColorModel.SetLocal(value))
                NotifyPropertyChanged(ColorModelChangedArgs);
        }
    }
}
