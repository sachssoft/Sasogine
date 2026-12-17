using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls;

public sealed partial class PageIndicator
{
    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(PageIndicator);

    /// <summary>Gets or sets the nonnegative number of displayed pages. Defaults to zero.</summary>
    [StyleProperty(Category = "Behavior", Min = 0, Step = 1)]
    public int PageCount
    {
        get => _stylePageCount.Value;
        set
        {
            VerifyTreeMutation();
            ValidateCount(value);
            if (_stylePageCount.SetLocal(value))
            {
                NotifyPropertyChanged(PageCountChangedArgs);
                NotifySelection();
            }
        }
    }

    /// <summary>Gets the effective selected page index or sets the requested index. Minus one clears selection.</summary>
    /// <remarks>Empty indicators report minus one. Indices above the page count are clamped.</remarks>
    [StyleProperty(Category = "Behavior", Min = -1, Step = 1)]
    public int SelectedIndex
    {
        get => Math.Clamp(_styleSelectedIndex.Value, -1, PageCount - 1);
        set
        {
            VerifyTreeMutation();
            ValidateIndex(value);
            if (_styleSelectedIndex.SetLocal(value))
                NotifySelection();
        }
    }

    /// <summary>Gets or sets whether the indicators are horizontally or vertically arranged.</summary>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation
    {
        get => _styleOrientation.Value;
        set
        {
            VerifyTreeMutation();
            ValidateOrientation(value);
            if (_styleOrientation.SetLocal(value))
                NotifyPropertyChanged(OrientationChangedArgs);
        }
    }

    /// <summary>Gets or sets the positive logical size of each indicator. Defaults to 16.</summary>
    [StyleProperty(Category = "Layout", Step = 1, Unit = "px")]
    public float IndicatorSize
    {
        get => _styleIndicatorSize.Value;
        set
        {
            VerifyTreeMutation();
            ValidateIndicatorSize(value);
            if (_styleIndicatorSize.SetLocal(value))
                NotifyPropertyChanged(IndicatorSizeChangedArgs);
        }
    }

    /// <summary>Gets or sets the nonnegative logical gap between indicators. Defaults to 6.</summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float IndicatorSpacing
    {
        get => _styleIndicatorSpacing.Value;
        set
        {
            VerifyTreeMutation();
            ValidateSpacing(value);
            if (_styleIndicatorSpacing.SetLocal(value))
                NotifyPropertyChanged(IndicatorSpacingChangedArgs);
        }
    }

    /// <summary>Gets or sets whether the dots can receive pointer and keyboard activation. Defaults to true.</summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsInteractive
    {
        get => _styleIsInteractive.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleIsInteractive.SetLocal(value))
                NotifyPropertyChanged(IsInteractiveChangedArgs);
        }
    }

    /// <summary>Gets or sets the optional legacy dot style used by an owning carousel.</summary>
    internal string? DotStyleId { get; set; }

    /// <summary>Gets or sets whether the indicator handles navigation keys rather than leaving them to an owning control.</summary>
    internal bool NavigateWithKeyboard { get; set; } = true;
}
