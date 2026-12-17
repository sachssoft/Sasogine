using Sachssoft.Engine;
using System;

namespace Sachssoft.Engine.Controls.Layouts;

public partial class WrapPanel
{
    /// <inheritdoc/>
    protected override string? DefaultStyleName => null;

    /// <inheritdoc/>
    protected override bool DrawsDecoration => false;

    /// <summary>
    /// Gets or sets the horizontal or vertical direction in which children are added before wrapping; defaults to horizontal.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation
    {
        get => ConfigOrientation;
        set => ConfigOrientation = value;
    }

    /// <summary>
    /// Gets or sets the nonnegative spacing between children in a row or column; defaults to 8 logical UI units.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float Spacing
    {
        get => ConfigSpacing;
        set => ConfigSpacing = value;
    }

    /// <summary>
    /// Gets or sets the nonnegative spacing between wrapped rows or columns; defaults to 8 logical UI units.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float LineSpacing
    {
        get => ConfigLineSpacing;
        set => ConfigLineSpacing = value;
    }

    /// <summary>Gets or sets the spacing stored in the style property.</summary>
    internal float ConfigSpacing
    {
        get => _styleSpacing.Value;
        set
        {
            if (_styleSpacing.SetLocal(value))
                NotifyPropertyChanged(SpacingChangedArgs);
        }
    }

    /// <summary>Gets or sets the orientation stored in the style property.</summary>
    internal Orientation ConfigOrientation
    {
        get => _styleOrientation.Value;
        set
        {
            if (_styleOrientation.SetLocal(value))
                NotifyPropertyChanged(OrientationChangedArgs);
        }
    }

    /// <summary>Gets or sets the line spacing stored in the style property.</summary>
    internal float ConfigLineSpacing
    {
        get => _styleLineSpacing.Value;
        set
        {
            if (_styleLineSpacing.SetLocal(value))
                NotifyPropertyChanged(LineSpacingChangedArgs);
        }
    }
}
