using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Controls.Layouts;
using Sachssoft.Engine.Controls.Styling;
using Sachssoft.Engine.Input;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

public partial class Carousel
{
    private ItemsProjection<Control> Projection => _dataItems ??= new ItemsProjection<Control>(InvalidateMeasure);

    /// <summary>Gets or sets the observable data source for the displayed items.</summary>
    public System.Collections.IEnumerable? ItemsSource
    {
        get => _dataItems?.Source;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(_dataItems?.Source, value))
                return;
            Projection.SetSource(value, Items.Count != 0);
            if (Workspace is not null)
                Projection.Attach();
            CollectionChanged(DataItemsSourceChangedArgs);
        }
    }

    /// <summary>Gets or sets the factory used to present an entry from the data source.</summary>
    public ITemplate<object?, Control>? PageTemplate
    {
        get => _dataTemplate;
        set
        {
            VerifyTreeMutation();
            if (ReferenceEquals(_dataTemplate, value))
                return;
            _dataTemplate = value;
            Projection.Refresh(recreate: true);
        }
    }

    /// <summary>Gets retained pages. Any unowned Control can be used directly; no TabItem wrapper is required.</summary>
    /// <remarks>The first added page is selected automatically unless selection was explicitly cleared with -1.</remarks>
    public CarouselItemCollection Items
    {
        get;
    }

    /// <summary>Gets or sets the selected page index. Minus one explicitly hides all pages.</summary>
    /// <exception cref = "ArgumentOutOfRangeException">The index is outside [-1, Items.Count).</exception>
    public int SelectedIndex
    {
        get => _selectedIndex;
        set
        {
            VerifyTreeMutation();
            ValidateIndex(value);
            _selectionCleared = value == -1;
            Select(value, value < _selectedIndex ? -1 : 1, true);
        }
    }

    /// <summary>Gets or sets the selected retained page. Null clears selection.</summary>
    /// <exception cref = "ArgumentException">The supplied control is not a page in this carousel.</exception>
    public Control? SelectedItem
    {
        get => _selectedItem;
        set
        {
            int index = value is null ? -1 : Items.IndexOf(value);
            if (value is not null && index < 0)
                throw new ArgumentException("The control is not a carousel page.", nameof(value));
            SelectedIndex = index;
        }
    }

    /// <summary>Gets the retained previous-page button for optional customization.</summary>
    public Button PreviousButton => _previous;

    /// <summary>Gets the retained next-page button for optional customization.</summary>
    public Button NextButton => _next;

    /// <summary>Gets the arranged page viewport in workspace logical coordinates.</summary>
    public Bounds2 ViewportBounds => _viewport;

    /// <summary>Gets whether an outgoing page is currently transitioning to the selected page.</summary>
    public bool IsTransitioning => _outgoing is not null;

    /// <summary>Gets normalized transition progress, or one when no transition is active.</summary>
    public float TransitionProgress => _progress;

    /// <inheritdoc/>
    protected override string DefaultStyleName => "Carousel";

    /// <summary>Gets whether pages and swipe distances use the horizontal axis.</summary>
    private bool Horizontal => Orientation == Orientation.Horizontal;

    /// <summary>Gets or sets the page and swipe axis. Defaults to Horizontal.</summary>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation
    {
        get => _styleOrientation.Value;
        set
        {
            VerifyTreeMutation();
            if (value is not (Orientation.Horizontal or Orientation.Vertical))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleOrientation.SetLocal(value))
                NotifyPropertyChanged(OrientationArgs);
        }
    }

    /// <summary>Gets or sets the enabled navigation inputs. Defaults to All; flags can be combined.</summary>
    [StyleProperty(Category = "Behavior")]
    public CarouselNavigationMode NavigationMode
    {
        get => _styleNavigationMode.Value;
        set
        {
            VerifyTreeMutation();
            if ((value & ~CarouselNavigationMode.All) != 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleNavigationMode.SetLocal(value))
                NotifyPropertyChanged(NavigationModeArgs);
        }
    }

    /// <summary>Gets or sets whether clickable page indicators are shown. Defaults to true.</summary>
    [StyleProperty(Category = "Appearance")]
    public bool ShowIndicators
    {
        get => _styleShowIndicators.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleShowIndicators.SetLocal(value))
                NotifyPropertyChanged(ShowIndicatorsArgs);
        }
    }

    /// <summary>Gets or sets whether Next and Previous wrap at the collection boundaries. Defaults to false.</summary>
    [StyleProperty(Category = "Behavior")]
    public bool IsLooping
    {
        get => _styleIsLooping.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleIsLooping.SetLocal(value))
                NotifyPropertyChanged(IsLoopingArgs);
        }
    }

    /// <summary>Gets or sets the page transition effect. Defaults to Slide.</summary>
    [StyleProperty(Category = "Animation")]
    public CarouselTransition Transition
    {
        get => _styleTransition.Value;
        set
        {
            VerifyTreeMutation();
            if (value is < CarouselTransition.None or > CarouselTransition.Fade)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleTransition.SetLocal(value))
                NotifyPropertyChanged(TransitionArgs);
        }
    }

    /// <summary>Gets or sets the finite transition duration in seconds. Zero switches immediately. Defaults to 0.25.</summary>
    [StyleProperty(Category = "Animation", Min = 0, Unit = "s")]
    public float TransitionDuration
    {
        get => _styleTransitionDuration.Value;
        set
        {
            VerifyTreeMutation();
            ValidateNumber(value, false);
            if (_styleTransitionDuration.SetLocal(value))
                NotifyPropertyChanged(TransitionDurationArgs);
        }
    }

    /// <summary>Gets or sets the positive movement threshold in logical UI units before a swipe takes capture. Defaults to 24.</summary>
    [StyleProperty(Category = "Interaction")]
    public float SwipeThreshold
    {
        get => _styleSwipeThreshold.Value;
        set
        {
            VerifyTreeMutation();
            ValidateNumber(value, true);
            if (_styleSwipeThreshold.SetLocal(value))
                NotifyPropertyChanged(SwipeThresholdArgs);
        }
    }

    /// <summary>Gets or sets the positive logical size of navigation buttons. Defaults to 36.</summary>
    [StyleProperty(Category = "Layout")]
    public float NavigationButtonSize
    {
        get => _styleNavigationButtonSize.Value;
        set
        {
            VerifyTreeMutation();
            ValidateNumber(value, true);
            if (_styleNavigationButtonSize.SetLocal(value))
                NotifyPropertyChanged(NavigationButtonSizeArgs);
        }
    }

    /// <summary>Gets or sets the positive logical size of each page indicator. Defaults to 16.</summary>
    [StyleProperty(Category = "Layout")]
    public float IndicatorSize
    {
        get => _styleIndicatorSize.Value;
        set
        {
            VerifyTreeMutation();
            ValidateNumber(value, true);
            if (_styleIndicatorSize.SetLocal(value))
                NotifyPropertyChanged(IndicatorSizeArgs);
        }
    }

    /// <summary>Gets or sets the nonnegative logical gap between page indicators. Defaults to 6.</summary>
    [StyleProperty(Category = "Layout")]
    public float IndicatorSpacing
    {
        get => _styleIndicatorSpacing.Value;
        set
        {
            VerifyTreeMutation();
            ValidateNumber(value, false);
            if (_styleIndicatorSpacing.SetLocal(value))
                NotifyPropertyChanged(IndicatorSpacingArgs);
        }
    }

    /// <summary>Gets or sets the nonnegative logical gap between the page and navigation controls. Defaults to 8.</summary>
    [StyleProperty(Category = "Layout")]
    public float Spacing
    {
        get => _styleSpacing.Value;
        set
        {
            VerifyTreeMutation();
            ValidateNumber(value, false);
            if (_styleSpacing.SetLocal(value))
                NotifyPropertyChanged(SpacingArgs);
        }
    }

    /// <summary>Gets or sets the finite automatic page interval in seconds. Zero disables automatic advancement. Defaults to zero.</summary>
    [StyleProperty(Category = "Animation", Min = 0, Unit = "s")]
    public float AutoPlayInterval
    {
        get => _styleAutoPlayInterval.Value;
        set
        {
            VerifyTreeMutation();
            ValidateNumber(value, false);
            if (_styleAutoPlayInterval.SetLocal(value))
                NotifyPropertyChanged(AutoPlayIntervalArgs);
        }
    }
}
