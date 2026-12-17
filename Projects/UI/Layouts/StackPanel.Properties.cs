using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using System;

namespace Sachssoft.Engine.Controls.Layouts;

public partial class StackPanel
{
    /// <inheritdoc/>
    protected override string? DefaultStyleName => null;

    /// <inheritdoc/>
    protected override bool DrawsDecoration => false;

    /// <summary>
    /// Gets the effective Orientation value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation { get => ConfigOrientation; set => ConfigOrientation = value; }

    /// <summary>
    /// Gets the effective Spacing value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public float Spacing { get => ConfigSpacing; set => ConfigSpacing = value; }

    internal Orientation ConfigOrientation
    {
        get => _styleOrientation.Value;
        set
        {
            if (_styleOrientation.SetLocal(value))
                NotifyPropertyChanged(OrientationChangedArgs);
        }
    }

    internal float ConfigSpacing
    {
        get => _styleSpacing.Value;
        set
        {
            if (_styleSpacing.SetLocal(value))
                NotifyPropertyChanged(SpacingChangedArgs);
        }
    }
}
