namespace Sachssoft.Engine.Controls;

public partial class HeaderContentControl
{
    /// <summary>Gets or sets header data. Controls are presented directly; other values use their text representation.</summary>
    /// <remarks>Null removes the presented header content. Reassign an object to refresh its text representation.</remarks>
    public object? HeaderContent
    {
        get => _headerHost.Content;
        set
        {
            VerifyTreeMutation();
            _headerHost.Content = value;
        }
    }

    /// <summary>Gets the control presenting the header data, or null for empty header data.</summary>
    public Control? HeaderContentPresenter => _headerHost.ContentPresenter;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "HeaderContentControl";

    /// <summary>Gets the larger of HeaderHeight and the measured header height.</summary>
    protected float EffectiveHeaderHeight => MathF.Max(HeaderHeight, HeaderContent is null ? 0 : _headerHost.DesiredSize.Height);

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
