using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls;

public abstract partial class OrientedRangeControl
{
    /// <summary>Gets or sets the horizontal or vertical layout direction; defaults to horizontal.</summary>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation
    {
        get => _styleOrientation.Value;
        set
        {
            if (_styleOrientation.SetLocal(value))
                NotifyPropertyChanged(OrientationChangedArgs);
        }
    }
}
