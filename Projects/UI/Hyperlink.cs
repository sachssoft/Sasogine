using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Sachssoft.Engine.Controls.Brushes;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

/// <summary>A text-style button with commands, optional navigation requests and a visited state.</summary>
/// <remarks>
/// Assign Content just as for Button; scalar values use a cached TextBlock presenter.
/// Activate through pointer, keyboard, PerformClick or poll IsPressed after Workspace.Update.
/// URI targets are dispatched through NavigateRequested; the host chooses how to navigate.
/// The control never starts an external application automatically.
/// </remarks>
public partial class Hyperlink : ButtonBase
{
    /// <summary>Caches the HoverForeground notification.</summary>
    private static readonly PropertyChangedEventArgs HoverForegroundArgs = new(nameof(HoverForeground));

    /// <summary>Caches visited-state notifications.</summary>
    private static readonly PropertyChangedEventArgs IsVisitedArgs = new(nameof(IsVisited));

    /// <summary>Caches navigation target notifications.</summary>
    private static readonly PropertyChangedEventArgs NavigateUriArgs = new(nameof(NavigateUri));

    /// <summary>Caches the PressedForeground notification.</summary>
    private static readonly PropertyChangedEventArgs PressedForegroundArgs = new(nameof(PressedForeground));

    /// <summary>Caches the Underline notification.</summary>
    private static readonly PropertyChangedEventArgs UnderlineArgs = new(nameof(Underline));

    /// <summary>Caches the VisitedForeground notification.</summary>
    private static readonly PropertyChangedEventArgs VisitedForegroundArgs = new(nameof(VisitedForeground));

    /// <summary>Stores the styled HoverForeground and its optional local override.</summary>
    private StyleProperty<Brush> _hoverForeground = new(new Color(126, 200, 255).ToBrush());

    /// <summary>Stores the styled PressedForeground and its optional local override.</summary>
    private StyleProperty<Brush> _pressedForeground = new(new Color(60, 130, 210).ToBrush());

    /// <summary>Stores the styled VisitedForeground and its optional local override.</summary>
    private StyleProperty<Brush> _visitedForeground = new(new Color(178, 147, 232).ToBrush());

    /// <summary>Stores the styled Underline and its optional local override.</summary>
    private StyleProperty<bool> _underline = new(true);

    /// <summary>Stores the optional absolute or relative navigation target.</summary>
    private Uri? _navigateUri;

    /// <summary>Stores whether an activation has occurred since the last reset or target change.</summary>
    private bool _isVisited;

    /// <summary>Occurs after Clicked, command execution and the visited-state transition when NavigateUri is set.</summary>
    /// <remarks>The handler reads NavigateUri and performs platform-specific or internal navigation.</remarks>
    public event EventHandler? NavigateRequested;

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(Hyperlink);

    /// <summary>Gets or sets whether the link has been activated. Changing the target resets this state.</summary>
    public bool IsVisited { get => _isVisited; set => SetNotify(ref _isVisited, value, IsVisitedArgs); }

    /// <summary>Gets or sets an optional absolute or relative URI; null provides command-only activation.</summary>
    /// <remarks>Changing the original URI text resets IsVisited. The host handles NavigateRequested.</remarks>
    public Uri? NavigateUri
    {
        get => _navigateUri;
        set
        {
            if (_navigateUri?.OriginalString == value?.OriginalString)
                return;
            _navigateUri = value;
            IsVisited = false;
            NotifyPropertyChanged(NavigateUriArgs);
        }
    }

    /// <summary>Gets the current presentation brush without changing layout or control properties.</summary>
    internal Brush EffectiveForeground => !IsAvailable() ? DisabledForeground : IsHeld ? PressedForeground : IsPointerOver || IsFocused ? HoverForeground : IsVisited ? VisitedForeground : Foreground;

    /// <summary>Gets or sets the foreground brush while the link is hovered or keyboard-focused.</summary>
    [StyleProperty(Category = "Typography")]
    public Brush HoverForeground
    {
        get => _hoverForeground.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_hoverForeground.SetLocal(value))
                NotifyBrushChanged(HoverForegroundArgs);
        }
    }

    /// <summary>Gets or sets the foreground brush while activation is held.</summary>
    [StyleProperty(Category = "Typography")]
    public Brush PressedForeground
    {
        get => _pressedForeground.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_pressedForeground.SetLocal(value))
                NotifyBrushChanged(PressedForegroundArgs);
        }
    }

    /// <summary>Gets or sets whether generated text content is underlined. Defaults to true.</summary>
    [StyleProperty(Category = "Typography")]
    public bool Underline
    {
        get => _underline.Value;
        set
        {
            if (_underline.SetLocal(value))
                NotifyPropertyChanged(UnderlineArgs);
        }
    }

    /// <summary>Gets or sets the foreground brush after activation when the link is neither hovered nor held.</summary>
    [StyleProperty(Category = "Typography")]
    public Brush VisitedForeground
    {
        get => _visitedForeground.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_visitedForeground.SetLocal(value))
                NotifyBrushChanged(VisitedForegroundArgs);
        }
    }

    /// <inheritdoc/>
    protected override TextBlock CreateTextPresenter(string text) => new HyperlinkTextPresenter(this)
    {
        Text = text
    };

    /// <summary>Activates the command, records the visited state and requests navigation for the current target.</summary>
    protected override void OnClick()
    {
        if (!IsAvailable() || !CanExecute)
            return;
        base.OnClick();
        IsVisited = true;
        if (NavigateUri is not null)
            NavigateRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Collects the effective brushes used by this control's visual presentation.</summary>
    /// <param name="brushes">The reference-identity set receiving non-null brushes.</param>
    protected override void CollectVisualBrushes(HashSet<Brush> brushes)
    {
        base.CollectVisualBrushes(brushes);
        brushes.Add(HoverForeground);
        brushes.Add(PressedForeground);
        brushes.Add(VisitedForeground);
    }

    /// <summary>Leaves text rendering to the presenter without drawing a button background.</summary>
    /// <param name = "context">The current drawing context.</param>
    protected override void OnDraw(ControlDrawContext context)
    {
    }

    /// <summary>Keeps appearance and navigation changes from invalidating cached geometry.</summary>
    /// <param name = "notification">The effective property change.</param>
    protected override void OnPropertyChanged(PropertyChangedEventArgs notification)
    {
        if (notification.PropertyName is nameof(IsVisited) or nameof(NavigateUri) or nameof(HoverForeground) or nameof(PressedForeground) or nameof(VisitedForeground) or nameof(Underline))
        {
            InvalidateVisual();
            return;
        }
        base.OnPropertyChanged(notification);
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(HoverForeground):
                    if (_hoverForeground.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(HoverForegroundArgs);
                    break;
                case nameof(PressedForeground):
                    if (_pressedForeground.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(PressedForegroundArgs);
                    break;
                case nameof(Underline):
                    if (_underline.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(UnderlineArgs);
                    break;
                case nameof(VisitedForeground):
                    if (_visitedForeground.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(VisitedForegroundArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(HoverForeground) => _hoverForeground.HasLocalValue,
        nameof(PressedForeground) => _pressedForeground.HasLocalValue,
        nameof(Underline) => _underline.HasLocalValue,
        nameof(VisitedForeground) => _visitedForeground.HasLocalValue,
        _ => base.IsStyleLocal(property)};

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(HoverForeground):
                if (_hoverForeground.ClearLocal())
                    NotifyBrushChanged(HoverForegroundArgs);
                break;
            case nameof(PressedForeground):
                if (_pressedForeground.ClearLocal())
                    NotifyBrushChanged(PressedForegroundArgs);
                break;
            case nameof(Underline):
                if (_underline.ClearLocal())
                    NotifyPropertyChanged(UnderlineArgs);
                break;
            case nameof(VisitedForeground):
                if (_visitedForeground.ClearLocal())
                    NotifyBrushChanged(VisitedForegroundArgs);
                break;
            default:
                base.ResetStyleProperty(property);
                break;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
        _hoverForeground.BeginStyle(new Color(126, 200, 255).ToBrush());
        _pressedForeground.BeginStyle(new Color(60, 130, 210).ToBrush());
        _underline.BeginStyle(true);
        _visitedForeground.BeginStyle(new Color(178, 147, 232).ToBrush());
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_hoverForeground.CommitStyle())
            NotifyBrushChanged(HoverForegroundArgs);
        if (_pressedForeground.CommitStyle())
            NotifyBrushChanged(PressedForegroundArgs);
        if (_underline.CommitStyle())
            NotifyPropertyChanged(UnderlineArgs);
        if (_visitedForeground.CommitStyle())
            NotifyBrushChanged(VisitedForegroundArgs);
    }
}
