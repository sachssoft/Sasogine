
using System;
using System.ComponentModel;
using System.Windows.Input;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// Represents a split button consisting of an independent primary
/// command button and a secondary dropdown button.
/// </summary>
/// <remarks>
/// <para>
/// The primary button executes its command after raising its
/// Clicked event. The dropdown button opens an associated
/// context menu without executing the primary command.
/// </para>
/// <para>
/// Both buttons maintain independent enabled states.
/// A primary command that cannot execute does not disable
/// the dropdown button.
/// </para>
/// <para>
/// Content, command, command parameter, and menu properties
/// are forwarded to their respective child controls.
/// </para>
/// </remarks>
public partial class SplitButton : ContainerControl
{
    /// <summary>Identifies changes to Command.</summary>
    private static readonly PropertyChangedEventArgs CommandArgs = new(nameof(Command));

    /// <summary>Identifies changes to Content.</summary>
    private static readonly PropertyChangedEventArgs ContentArgs = new(nameof(Content));

    /// <summary>Identifies changes to Menu.</summary>
    private static readonly PropertyChangedEventArgs MenuArgs = new(nameof(Menu));

    /// <summary>Identifies changes to CommandParameter.</summary>
    private static readonly PropertyChangedEventArgs ParameterArgs = new(nameof(CommandParameter));

    /// <summary>Identifies changes to ContentPresenter.</summary>
    private static readonly PropertyChangedEventArgs PresenterArgs = new(nameof(ContentPresenter));

    /// <summary>Stores arrow width.</summary>
    private const float ArrowWidth = 28f;

    /// <summary>Stores primary.</summary>
    private readonly Button _primary = new();

    /// <summary>Stores arrow.</summary>
    private readonly DropDownButton _arrow = new()
    {
        Width = ArrowWidth,
        MinWidth = 0,
        Padding = Insets2.Zero
    };

    /// <summary>
    /// Initializes a new instance of the <see cref="SplitButton"/> class
    /// and creates its primary and dropdown buttons.
    /// </summary>
    public SplitButton()
    {
        base.Add(_primary);
        base.Add(_arrow);

        _primary.PropertyChanged += OnPrimaryPropertyChanged;
        _arrow.PropertyChanged += OnArrowPropertyChanged;
    }

    /// <summary>
    /// Forwards relevant primary button property changes
    /// to the corresponding split button properties.
    /// </summary>
    private void OnPrimaryPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        switch (args.PropertyName)
        {
            case nameof(Content):
                NotifyPropertyChanged(ContentArgs);
                break;

            case nameof(ContentPresenter):
                NotifyPropertyChanged(PresenterArgs);
                break;

            case nameof(Command):
                NotifyPropertyChanged(CommandArgs);
                break;

            case nameof(CommandParameter):
                NotifyPropertyChanged(ParameterArgs);
                break;
        }
    }

    /// <summary>
    /// Forwards dropdown menu changes to the split button.
    /// </summary>
    private void OnArrowPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        if (args.PropertyName == nameof(DropDownButton.Menu))
            NotifyPropertyChanged(MenuArgs);
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        _primary.Measure(context, available);
        _arrow.Measure(context, available);

        return new Size2(
            _primary.DesiredSize.Width + ArrowWidth,
            float.Max(_primary.DesiredSize.Height, _arrow.DesiredSize.Height));
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 bounds)
    {
        float arrowWidth = float.Min(ArrowWidth, bounds.Width);
        float primaryWidth = bounds.Width - arrowWidth;

        _primary.Arrange(new Bounds2(
            bounds.X, bounds.Y, primaryWidth, bounds.Height), true);

        _arrow.Arrange(new Bounds2(
            bounds.X + primaryWidth, bounds.Y, arrowWidth, bounds.Height), true);
    }
}
