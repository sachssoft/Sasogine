using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public partial class StatusStrip
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(StatusStrip);

    /// <summary>
    /// Gets or sets the slot length along the containing StatusBar's orientation.
    /// Defaults to Auto. Proportional lengths divide remaining space by weight;
    /// under an unbounded measurement they use content size. Changes invalidate layout.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public GridLength Length
    {
        get => _length.Value;
        set
        {
            if (_length.SetLocal(value))
                NotifyPropertyChanged(LengthChangedArgs);
        }
    }
}
