namespace Sachssoft.Engine.Controls;

public partial class GroupBox
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => "GroupBox";

    /// <summary>Gets the larger of HeaderHeight and the measured header height.</summary>
    protected float EffectiveHeaderHeight => MathF.Max(HeaderHeight, HeaderContent is null ? 0 : HeaderHost.DesiredSize.Height);

    /// <summary>
    /// Gets or sets the minimum height reserved for the header, in logical pixels.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float HeaderHeight
    {
        get => _HeaderHeight.Value;
        set
        {
            if (_HeaderHeight.SetLocal(value))
                NotifyPropertyChanged(HeaderHeightArgs);
        }
    }
}
