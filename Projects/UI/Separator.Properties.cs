using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public sealed partial class Separator
{
    /// <summary>Gets or sets the direction of the separator line.</summary>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation
    {
        get => _styleOrientation.Value;
        set
        {
            if (_styleOrientation.SetLocal(value))
                NotifyPropertyChanged(OrientationArgs);
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(Separator);

    /// <inheritdoc/>
    protected override bool DrawsDecoration => false;
}
