using System.Collections.Generic;
using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System;
using System.ComponentModel;
using WindowSizing = Sachssoft.Engine.Controls.SizeToContent;
using ClosePlacement = Sachssoft.Engine.Controls.CloseButtonPlacement;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// Represents a movable and resizable window hosted by a workspace overlay.
/// </summary>
/// <remarks>
/// Supports title bar interaction, pointer-based moving and resizing,
/// optional closing, and style-configurable window properties.
/// </remarks>
public partial class Window : ContentControl
{
    /// <summary>Identifies changes to CanClose.</summary>
    private static readonly PropertyChangedEventArgs CanCloseChangedArgs = new(nameof(CanClose));

    /// <summary>Identifies changes to CanMove.</summary>
    private static readonly PropertyChangedEventArgs CanMoveChangedArgs = new(nameof(CanMove));

    /// <summary>Identifies changes to CanResize.</summary>
    private static readonly PropertyChangedEventArgs CanResizeChangedArgs = new(nameof(CanResize));

    /// <summary>Caches the CloseButtonHeight notification.</summary>
    private static readonly PropertyChangedEventArgs CloseButtonHeightChangedArgs = new(nameof(CloseButtonHeight));

    /// <summary>Caches the CloseButtonIconSize notification.</summary>
    private static readonly PropertyChangedEventArgs CloseButtonIconSizeChangedArgs = new(nameof(CloseButtonIconSize));

    /// <summary>Caches the CloseButtonMargin notification.</summary>
    private static readonly PropertyChangedEventArgs CloseButtonMarginChangedArgs = new(nameof(CloseButtonMargin));

    /// <summary>Identifies changes to CloseButtonPlacement.</summary>
    private static readonly PropertyChangedEventArgs CloseButtonPlacementArgs = new(nameof(CloseButtonPlacement));

    /// <summary>Caches the CloseButtonStyle notification.</summary>
    private static readonly PropertyChangedEventArgs CloseButtonStyleChangedArgs = new(nameof(CloseButtonStyle));

    /// <summary>Caches the CloseButtonWidth notification.</summary>
    private static readonly PropertyChangedEventArgs CloseButtonWidthChangedArgs = new(nameof(CloseButtonWidth));

    /// <summary>Identifies changes to Position.</summary>
    private static readonly PropertyChangedEventArgs PositionChangedArgs = new(nameof(Position));

    /// <summary>Caches the Shadow notification.</summary>
    private static readonly PropertyChangedEventArgs ShadowChangedArgs = new(nameof(Shadow));

    /// <summary>Caches the ShadowOffset notification.</summary>
    private static readonly PropertyChangedEventArgs ShadowOffsetChangedArgs = new(nameof(ShadowOffset));

    /// <summary>Caches the ShadowOpacity notification.</summary>
    private static readonly PropertyChangedEventArgs ShadowOpacityChangedArgs = new(nameof(ShadowOpacity));

    /// <summary>Caches the ShadowSize notification.</summary>
    private static readonly PropertyChangedEventArgs ShadowSizeChangedArgs = new(nameof(ShadowSize));

    /// <summary>Identifies changes to ShowCloseButton.</summary>
    private static readonly PropertyChangedEventArgs ShowCloseButtonArgs = new(nameof(ShowCloseButton));

    /// <summary>Caches the ShowShadow notification.</summary>
    private static readonly PropertyChangedEventArgs ShowShadowChangedArgs = new(nameof(ShowShadow));

    /// <summary>Caches the ShowTitlebar notification.</summary>
    private static readonly PropertyChangedEventArgs ShowTitlebarChangedArgs = new(nameof(ShowTitlebar));

    /// <summary>Identifies changes to SizeToContent.</summary>
    private static readonly PropertyChangedEventArgs SizeToContentArgs = new(nameof(SizeToContent));

    /// <summary>Identifies changes to Title.</summary>
    private static readonly PropertyChangedEventArgs TitleChangedArgs = new(nameof(Title));

    /// <summary>Caches the TitleHorizontalAlignment notification.</summary>
    private static readonly PropertyChangedEventArgs TitleHorizontalAlignmentChangedArgs = new(nameof(TitleHorizontalAlignment));

    /// <summary>Caches the TitlePadding notification.</summary>
    private static readonly PropertyChangedEventArgs TitlePaddingChangedArgs = new(nameof(TitlePadding));

    /// <summary>Caches the TitleVerticalAlignment notification.</summary>
    private static readonly PropertyChangedEventArgs TitleVerticalAlignmentChangedArgs = new(nameof(TitleVerticalAlignment));

    /// <summary>Caches the TitlebarBackground notification.</summary>
    private static readonly PropertyChangedEventArgs TitlebarBackgroundChangedArgs = new(nameof(TitlebarBackground));

    /// <summary>Caches the TitlebarFontSize notification.</summary>
    private static readonly PropertyChangedEventArgs TitlebarFontSizeChangedArgs = new(nameof(TitlebarFontSize));

    /// <summary>Identifies changes to TitlebarHeight.</summary>
    private static readonly PropertyChangedEventArgs TitlebarHeightChangedArgs = new(nameof(TitlebarHeight));

    /// <summary>Caches the TitlebarForeground notification.</summary>
    private static readonly PropertyChangedEventArgs TitlebarForegroundChangedArgs = new(nameof(TitlebarForeground));

    /// <summary>Stores the title font resolved during layout for use during drawing.</summary>
    private IFont? _titleFont;

    /// <summary>Stores the window size at the start of resizing.</summary>
    private Size2 _startSize;

    /// <summary>Caches the measured title text size.</summary>
    private Size2 _titleSize;

    /// <summary>Stores the styled or locally assigned close button placement.</summary>
    private StyleProperty<ClosePlacement> _styleCloseButtonPlacement = new(ClosePlacement.Right);

    /// <summary>Stores the local and styled Shadow values.</summary>
    private StyleProperty<Brush> _styleShadow = new(Color.Black.ToBrush());

    /// <summary>Stores the default titlebar background brush.</summary>
    private readonly Brush _defaultTitlebarBackground = new Color(36, 46, 62).ToBrush();

    /// <summary>Stores the local and styled TitlebarBackground values.</summary>
    private StyleProperty<Brush?> _styleTitlebarBackground = new(null);

    /// <summary>Stores the local and styled TitlebarForeground values.</summary>
    private StyleProperty<Brush?> _styleTitlebarForeground = new(null);

    /// <summary>Stores the local and styled CloseButtonMargin values.</summary>
    private StyleProperty<Insets2> _styleCloseButtonMargin = new(Insets2.Zero);

    /// <summary>Stores the local and styled TitlePadding values.</summary>
    private StyleProperty<Insets2> _styleTitlePadding = new(new Insets2(12, 0));

    /// <summary>Stores the local and styled TitleHorizontalAlignment values.</summary>
    private StyleProperty<LayoutAlignment> _styleTitleHorizontalAlignment = new(LayoutAlignment.Start);

    /// <summary>Stores the local and styled TitleVerticalAlignment values.</summary>
    private StyleProperty<LayoutAlignment> _styleTitleVerticalAlignment = new(LayoutAlignment.Center);

    /// <summary>Stores the local and styled ShadowOffset values.</summary>
    private StyleProperty<Vector2> _styleShadowOffset = new(Vector2.Zero);

    /// <summary>Stores the styled or locally assigned position.</summary>
    private StyleProperty<Vector2?> _stylePosition = new(null);

    /// <summary>Stores the styled or locally assigned size to content.</summary>
    private StyleProperty<WindowSizing> _styleSizeToContent = new(WindowSizing.Manual);

    /// <summary>Stores the styled or locally assigned can close.</summary>
    private StyleProperty<bool> _styleCanClose = new(true);

    /// <summary>Stores the styled or locally assigned can move.</summary>
    private StyleProperty<bool> _styleCanMove = new(true);

    /// <summary>Stores the styled or locally assigned can resize.</summary>
    private StyleProperty<bool> _styleCanResize = new(true);

    /// <summary>Stores the styled or locally assigned show close button.</summary>
    private StyleProperty<bool> _styleShowCloseButton = new(true);

    /// <summary>Stores the local and styled ShowShadow values.</summary>
    private StyleProperty<bool> _styleShowShadow = new(true);

    /// <summary>Stores the local and styled ShowTitlebar values.</summary>
    private StyleProperty<bool> _styleShowTitlebar = new(true);

    /// <summary>Stores the local and styled CloseButtonIconSize values.</summary>
    private StyleProperty<float> _styleCloseButtonIconSize = new(16f);

    /// <summary>Stores the local and styled CloseButtonWidth values.</summary>
    private StyleProperty<float> _styleCloseButtonWidth = new(32f);

    /// <summary>Stores the local and styled ShadowOpacity values.</summary>
    private StyleProperty<float> _styleShadowOpacity = new(1f);

    /// <summary>Stores the local and styled ShadowSize values.</summary>
    private StyleProperty<float> _styleShadowSize = new(8f);

    /// <summary>Stores the styled or locally assigned titlebar height.</summary>
    private StyleProperty<float> _styleTitlebarHeight = new(36f);

    /// <summary>Stores the local and styled CloseButtonHeight values.</summary>
    private StyleProperty<float?> _styleCloseButtonHeight = new(null);

    /// <summary>Stores the local and styled TitlebarFontSize values.</summary>
    private StyleProperty<int?> _styleTitlebarFontSize = new(null);

    /// <summary>Stores the local and styled CloseButtonStyle values.</summary>
    private StyleProperty<string> _styleCloseButtonStyle = new(string.Empty);

    /// <summary>Stores the styled or locally assigned title.</summary>
    private StyleProperty<string> _styleTitle = new(string.Empty);

    /// <summary>Stores the original window position at the start of the interaction.</summary>
    private Vector2 _original;

    /// <summary>Stores the pointer position at the start of the interaction.</summary>
    private Vector2 _start;

    /// <summary>Indicates an active title-bar drag.</summary>
    private bool _moving;

    /// <summary>Indicates an active resize interaction.</summary>
    private bool _resizing;

    /// <summary>
    /// Occurs after the window has been closed by its hosting workspace.
    /// </summary>
    public event EventHandler? Closed;

    /// <summary>
    /// Initializes a new instance of the <see cref = "Window"/> class.
    /// </summary>
    public Window()
    {
    }

    /// <summary>Gets whether the width is determined by the content.</summary>
    private bool AutoWidth => SizeToContent is WindowSizing.Width or WindowSizing.WidthAndHeight;

    /// <summary>Gets whether the height is determined by the content.</summary>
    private bool AutoHeight => SizeToContent is WindowSizing.Height or WindowSizing.WidthAndHeight;

    /// <summary>Gets whether the title bar displays a close button.</summary>
    private bool HasCloseButton => ShowCloseButton && VisibleTitlebarHeight > 0;

    /// <summary>Gets the actual title-bar height, excluding a hidden title bar.</summary>
    private float VisibleTitlebarHeight => ShowTitlebar ? TitlebarHeight : 0f;

    /// <inheritdoc/>
    protected override float? LayoutWidth => AutoWidth ? null : base.LayoutWidth;

    /// <inheritdoc/>
    protected override float? LayoutHeight => AutoHeight ? null : base.LayoutHeight;

    /// <summary>Gets the visible close-button hit area in workspace coordinates, or an empty rectangle when hidden.</summary>
    public Bounds2 CloseButtonBounds => GetCloseButtonBounds();

    /// <summary>Gets or sets the dimensions fitted to content. Manual preserves configured dimensions; automatic axes ignore Width or Height without changing their stored values.</summary>
    /// <exception cref = "ArgumentOutOfRangeException">The sizing mode is unsupported.</exception>
    [StyleProperty(Category = "Layout")]
    public WindowSizing SizeToContent
    {
        get => _styleSizeToContent.Value;
        set
        {
            VerifyTreeMutation();
            if (value is not (WindowSizing.Manual or WindowSizing.Width or WindowSizing.Height or WindowSizing.WidthAndHeight))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleSizeToContent.SetLocal(value))
                NotifyPropertyChanged(SizeToContentArgs);
        }
    }

    /// <summary>Gets or sets the title-bar edge for the close button. The default is Right.</summary>
    /// <exception cref = "ArgumentOutOfRangeException">The placement is not Left or Right.</exception>
    [StyleProperty(Category = "Layout")]
    public ClosePlacement CloseButtonPlacement
    {
        get => _styleCloseButtonPlacement.Value;
        set
        {
            VerifyTreeMutation();
            if (value is not (ClosePlacement.Left or ClosePlacement.Right))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleCloseButtonPlacement.SetLocal(value))
                NotifyPropertyChanged(CloseButtonPlacementArgs);
        }
    }

    /// <summary>Gets or sets whether to display the close button independently of its enabled state.</summary>
    [StyleProperty(Category = "Appearance")]
    public bool ShowCloseButton
    {
        get => _styleShowCloseButton.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleShowCloseButton.SetLocal(value))
                NotifyPropertyChanged(ShowCloseButtonArgs);
        }
    }

    /// <summary>
    /// Gets or sets whether to show the title bar and reserve its layout space.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public bool ShowTitlebar
    {
        get => _styleShowTitlebar.Value;
        set
        {
            VerifyTreeMutation();

            if (_styleShowTitlebar.SetLocal(value))
                NotifyPropertyChanged(ShowTitlebarChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the horizontal alignment of the title within its available area.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied value is outside the supported range.</exception>
    [StyleProperty(Category = "Layout")]
    public LayoutAlignment TitleHorizontalAlignment
    {
        get => _styleTitleHorizontalAlignment.Value;
        set
        {
            VerifyTreeMutation();

            if (value is not (LayoutAlignment.Start or LayoutAlignment.Center or LayoutAlignment.End))
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleTitleHorizontalAlignment.SetLocal(value))
                NotifyPropertyChanged(TitleHorizontalAlignmentChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the vertical alignment of the title within its available area.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied value is outside the supported range.</exception>
    [StyleProperty(Category = "Layout")]
    public LayoutAlignment TitleVerticalAlignment
    {
        get => _styleTitleVerticalAlignment.Value;
        set
        {
            VerifyTreeMutation();

            if (value is not (LayoutAlignment.Start or LayoutAlignment.Center or LayoutAlignment.End))
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleTitleVerticalAlignment.SetLocal(value))
                NotifyPropertyChanged(TitleVerticalAlignmentChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the title's internal padding, excluding the close button.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied value is outside the supported range.</exception>
    [StyleProperty(Category = "Layout")]
    public Insets2 TitlePadding
    {
        get => _styleTitlePadding.Value;
        set
        {
            VerifyTreeMutation();

            if (!float.IsFinite(value.Horizontal) || !float.IsFinite(value.Vertical) || value.Left < 0 || value.Top < 0 || value.Right < 0 || value.Bottom < 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleTitlePadding.SetLocal(value))
                NotifyPropertyChanged(TitlePaddingChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the window appearance setting. Overrides the title-bar skin with a solid background color when explicitly set.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Brush TitlebarBackground
    {
        get => _styleTitlebarBackground.Value ?? _defaultTitlebarBackground;
        set
        {
            VerifyTreeMutation();

            ArgumentNullException.ThrowIfNull(value);

            if (_styleTitlebarBackground.SetLocal(value))
                NotifyBrushChanged(TitlebarBackgroundChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the title color, defaulting to the inherited text color.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Brush TitlebarForeground
    {
        get => _styleTitlebarForeground.Value ?? Foreground;
        set
        {
            VerifyTreeMutation();

            ArgumentNullException.ThrowIfNull(value);

            if (_styleTitlebarForeground.SetLocal(value))
                NotifyBrushChanged(TitlebarForegroundChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the close button's hit area width.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied value is outside the supported range.</exception>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float CloseButtonWidth
    {
        get => _styleCloseButtonWidth.Value;
        set
        {
            VerifyTreeMutation();

            if (!float.IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleCloseButtonWidth.SetLocal(value))
                NotifyPropertyChanged(CloseButtonWidthChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the close button's hit area height. Null uses the available title-bar height.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied value is outside the supported range.</exception>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float? CloseButtonHeight
    {
        get => _styleCloseButtonHeight.Value;
        set
        {
            VerifyTreeMutation();

            if (value is float height && (!float.IsFinite(height) || height < 0))
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleCloseButtonHeight.SetLocal(value))
                NotifyPropertyChanged(CloseButtonHeightChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the close button's margin within the title bar.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied value is outside the supported range.</exception>
    [StyleProperty(Category = "Layout")]
    public Insets2 CloseButtonMargin
    {
        get => _styleCloseButtonMargin.Value;
        set
        {
            VerifyTreeMutation();

            if (!float.IsFinite(value.Horizontal) || !float.IsFinite(value.Vertical) || value.Left < 0 || value.Top < 0 || value.Right < 0 || value.Bottom < 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleCloseButtonMargin.SetLocal(value))
                NotifyPropertyChanged(CloseButtonMarginChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the close glyph size, clamped to the button area.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied value is outside the supported range.</exception>
    [StyleProperty(Category = "Appearance", Min = 0, Step = 1, Unit = "px")]
    public float CloseButtonIconSize
    {
        get => _styleCloseButtonIconSize.Value;
        set
        {
            VerifyTreeMutation();

            if (!float.IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleCloseButtonIconSize.SetLocal(value))
                NotifyPropertyChanged(CloseButtonIconSizeChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the window appearance setting. Enables the existing skin shadow outside the window bounds.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public bool ShowShadow
    {
        get => _styleShowShadow.Value;
        set
        {
            VerifyTreeMutation();

            if (_styleShowShadow.SetLocal(value))
                NotifyPropertyChanged(ShowShadowChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the window appearance setting. Tints the skin shadow and sets the fallback shadow color.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Brush Shadow
    {
        get => _styleShadow.Value;
        set
        {
            VerifyTreeMutation();

            ArgumentNullException.ThrowIfNull(value);

            if (_styleShadow.SetLocal(value))
                NotifyBrushChanged(ShadowChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the shadow opacity multiplier from zero to one.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied value is outside the supported range.</exception>
    [StyleProperty(Category = "Appearance", Min = 0, Max = 1, Step = 0.05, Precision = 2)]
    public float ShadowOpacity
    {
        get => _styleShadowOpacity.Value;
        set
        {
            VerifyTreeMutation();

            if (!float.IsFinite(value) || value < 0 || value > 1)
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleShadowOpacity.SetLocal(value))
                NotifyPropertyChanged(ShadowOpacityChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the shadow extension outside the window bounds.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied value is outside the supported range.</exception>
    [StyleProperty(Category = "Appearance", Min = 0, Step = 1, Unit = "px")]
    public float ShadowSize
    {
        get => _styleShadowSize.Value;
        set
        {
            VerifyTreeMutation();

            if (!float.IsFinite(value) || value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleShadowSize.SetLocal(value))
                NotifyPropertyChanged(ShadowSizeChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the window appearance setting. Offsets the shadow without affecting layout or hit testing.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied value is outside the supported range.</exception>
    [StyleProperty(Category = "Appearance")]
    public Vector2 ShadowOffset
    {
        get => _styleShadowOffset.Value;
        set
        {
            VerifyTreeMutation();

            if (!float.IsFinite(value.X) || !float.IsFinite(value.Y))
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleShadowOffset.SetLocal(value))
                NotifyPropertyChanged(ShadowOffsetChangedArgs);
        }
    }

    /// <summary>Gets or sets the optional skin style supplying CloseButton and CloseGlyph parts. Empty uses the window's normal skin parts.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied value is invalid.</exception>
    [StyleProperty(Category = "Appearance")]
    public string CloseButtonStyle
    {
        get => _styleCloseButtonStyle.Value;
        set
        {
            VerifyTreeMutation();

            if (value is null)
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleCloseButtonStyle.SetLocal(value))
                NotifyPropertyChanged(CloseButtonStyleChangedArgs);
        }
    }

    /// <summary>Gets or sets an optional title-only font size. Null uses the inherited window font.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied value is invalid.</exception>
    [StyleProperty(Category = "Typography", Min = 1, Step = 1, Unit = "px")]
    public int? TitlebarFontSize
    {
        get => _styleTitlebarFontSize.Value;
        set
        {
            VerifyTreeMutation();

            if (value is <= 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleTitlebarFontSize.SetLocal(value))
                NotifyPropertyChanged(TitlebarFontSizeChangedArgs);
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "Window";

    /// <summary>
    /// Gets or sets the text displayed in the window's title bar.
    /// </summary>
    [StyleProperty(Category = "Content")]
    public string Title
    {
        get => ConfigTitle;
        set => ConfigTitle = value;
    }

    /// <summary>
    /// Gets or sets the window position in workspace coordinates.
    /// A null value allows the workspace to determine the position.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public Vector2? Position
    {
        get => ConfigPosition;
        set => ConfigPosition = value;
    }

    /// <summary>
    /// Gets or sets whether the window can be resized using its resize grip.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool CanResize
    {
        get => ConfigCanResize;
        set => ConfigCanResize = value;
    }

    /// <summary>
    /// Gets or sets whether the window can be moved by dragging its title bar.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool CanMove
    {
        get => ConfigCanMove;
        set => ConfigCanMove = value;
    }

    /// <summary>
    /// Gets or sets whether the visible title-bar close button accepts pointer input. False displays the button disabled; programmatic closing and dialog Escape handling are unaffected.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool CanClose
    {
        get => ConfigCanClose;
        set => ConfigCanClose = value;
    }

    /// <summary>
    /// Gets or sets the height of the title bar in pixels.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float TitlebarHeight
    {
        get => ConfigTitlebarHeight;
        set => ConfigTitlebarHeight = value;
    }

    /// <summary>
    /// Gets or sets the effective title used by the window.
    /// </summary>
    internal string ConfigTitle
    {
        get => _styleTitle.Value;
        set
        {
            if (_styleTitle.SetLocal(value))
                NotifyPropertyChanged(TitleChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the effective workspace position of the window.
    /// </summary>
    internal Vector2? ConfigPosition
    {
        get => _stylePosition.Value;
        set
        {
            if (_stylePosition.SetLocal(value))
                NotifyPropertyChanged(PositionChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the effective resize permission.
    /// </summary>
    internal bool ConfigCanResize
    {
        get => _styleCanResize.Value;
        set
        {
            if (_styleCanResize.SetLocal(value))
                NotifyPropertyChanged(CanResizeChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the effective movement permission.
    /// </summary>
    internal bool ConfigCanMove
    {
        get => _styleCanMove.Value;
        set
        {
            if (_styleCanMove.SetLocal(value))
                NotifyPropertyChanged(CanMoveChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the effective close permission.
    /// </summary>
    internal bool ConfigCanClose
    {
        get => _styleCanClose.Value;
        set
        {
            if (_styleCanClose.SetLocal(value))
                NotifyPropertyChanged(CanCloseChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the effective title bar height.
    /// </summary>
    internal float ConfigTitlebarHeight
    {
        get => _styleTitlebarHeight.Value;
        set
        {
            if (_styleTitlebarHeight.SetLocal(value))
                NotifyPropertyChanged(TitlebarHeightChangedArgs);
        }
    }

    /// <inheritdoc/>
    internal override Bounds2 ContentBounds => new(Bounds.X + Padding.Left, Bounds.Y + VisibleTitlebarHeight + Padding.Top, float.Max(0, Bounds.Width - Padding.Horizontal), float.Max(0, Bounds.Height - VisibleTitlebarHeight - Padding.Vertical));

    /// <summary>
    /// Requests that the hosting workspace close this window.
    /// </summary>
    /// <remarks>
    /// The removal is performed through the workspace mutation mechanism.
    /// Calling this method has no effect when the window is not attached
    /// to a workspace.
    /// </remarks>
    public virtual void Close()
    {
        Workspace? root = Workspace;
        if (root is not null)
            root.Mutate(() => root.CloseOverlay(this));
    }

    /// <summary>
    /// Notifies listeners that the window has been closed.
    /// </summary>
    internal virtual void NotifyClosed()
    {
        Closed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Calculates the visible close-button rectangle in workspace coordinates.</summary>
    /// <returns>The close-button bounds, or an empty rectangle if hidden.</returns>
    private Bounds2 GetCloseButtonBounds()
    {
        if (!HasCloseButton)
            return Bounds2.Zero;

        float barHeight = float.Min(VisibleTitlebarHeight, Bounds.Height);
        float width = float.Min(float.Max(0, Bounds.Width - CloseButtonMargin.Horizontal), CloseButtonWidth);
        float height = float.Min(float.Max(0, barHeight - CloseButtonMargin.Vertical), CloseButtonHeight ?? barHeight);
        float x = CloseButtonPlacement == ClosePlacement.Left ? Bounds.X + CloseButtonMargin.Left : Bounds.Right - CloseButtonMargin.Right - width;
        float y = Bounds.Y + CloseButtonMargin.Top + (float.Max(0, barHeight - CloseButtonMargin.Vertical) - height) * .5f;
        return new Bounds2(x, y, width, height);
    }

    /// <summary>Calculates the offset within the free title area.</summary>
    /// <param name="spare">The unused title area.</param>
    /// <param name="alignment">The requested alignment.</param>
    /// <returns>The offset from the start edge.</returns>
    private static float TitleOffset(float spare, LayoutAlignment alignment) => alignment switch
    {
        LayoutAlignment.Center => float.Max(0, spare) * .5f,
        LayoutAlignment.End => float.Max(0, spare),
        _ => 0f
    };

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        if (!float.IsFinite(TitlebarHeight) || TitlebarHeight < 0 || Position is Vector2 p && (!float.IsFinite(p.X) || !float.IsFinite(p.Y)))
        {
            throw new InvalidOperationException("Invalid window geometry.");
        }

        ArgumentNullException.ThrowIfNull(Title);
        if (SizeToContent is not (WindowSizing.Manual or WindowSizing.Width or WindowSizing.Height or WindowSizing.WidthAndHeight) || CloseButtonPlacement is not (ClosePlacement.Left or ClosePlacement.Right))
            throw new InvalidOperationException("Invalid window content sizing or close-button placement.");
        IFont baseFont = GetFont(context);

        if (TitlebarFontSize is <= 0)
            throw new InvalidOperationException("Invalid title font size.");

        _titleFont = TitlebarFontSize is int fontSize
            ? (Workspace ?? throw new InvalidOperationException("Attach the window before resolving a title font."))
                .ResolveFont(new ControlFontRequest(null, fontSize, null, null, baseFont), baseFont)
            : baseFont;
        _titleSize = _titleFont.Measure(Title);
        if (TitleHorizontalAlignment is not (LayoutAlignment.Start or LayoutAlignment.Center or LayoutAlignment.End) ||
            TitleVerticalAlignment is not (LayoutAlignment.Start or LayoutAlignment.Center or LayoutAlignment.End) ||
            !float.IsFinite(TitlePadding.Horizontal) || !float.IsFinite(TitlePadding.Vertical) || TitlePadding.Left < 0 || TitlePadding.Top < 0 || TitlePadding.Right < 0 || TitlePadding.Bottom < 0 ||
            !float.IsFinite(CloseButtonWidth) || CloseButtonWidth < 0 ||
            (CloseButtonHeight is float closeHeight && (!float.IsFinite(closeHeight) || closeHeight < 0)) ||
            !float.IsFinite(CloseButtonMargin.Horizontal) || !float.IsFinite(CloseButtonMargin.Vertical) || CloseButtonMargin.Left < 0 || CloseButtonMargin.Top < 0 || CloseButtonMargin.Right < 0 || CloseButtonMargin.Bottom < 0 ||
            !float.IsFinite(CloseButtonIconSize) || CloseButtonIconSize < 0 ||
            !float.IsFinite(ShadowOpacity) || ShadowOpacity < 0 || ShadowOpacity > 1 ||
            !float.IsFinite(ShadowSize) || ShadowSize < 0 ||
            !float.IsFinite(ShadowOffset.X) || !float.IsFinite(ShadowOffset.Y))
            throw new InvalidOperationException("Invalid window appearance settings.");

        float height = AutoHeight ? float.PositiveInfinity : MathF.Max(0, available.Height - VisibleTitlebarHeight);
        Size2 body = base.MeasureOverride(context, new Size2(AutoWidth ? float.PositiveInfinity : available.Width, height));
        // Reflow wrapping content when its natural width exceeds the workspace constraint.
        bool constrainedWidth = AutoWidth && body.Width > available.Width;
        if (constrainedWidth)
            body = base.MeasureOverride(context, new Size2(available.Width, height));
        float titleWidth = ShowTitlebar ? _titleSize.Width + (HasCloseButton ? CloseButtonWidth + CloseButtonMargin.Horizontal : 0) + TitlePadding.Horizontal - Padding.Horizontal : 0;
        return new Size2(AutoWidth ? MathF.Max(constrainedWidth ? available.Width : body.Width, MathF.Max(0, titleWidth)) : MathF.Max(160, body.Width), AutoHeight ? body.Height + VisibleTitlebarHeight : MathF.Max(80, body.Height + VisibleTitlebarHeight));
    }

    /// <inheritdoc/>
    protected override void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
        var e = args.Input;
        Vector2 p = e.Position;
        float x = p.X - Bounds.X;
        float y = p.Y - Bounds.Y;
        if (e.Type == ControlInputEventType.PointerDown && e.Button == MouseButton.Left)
        {
            if (HasCloseButton && CloseButtonBounds.Width > 0 && CloseButtonBounds.Height > 0 && Contains(CloseButtonBounds, p.X, p.Y))
            {
                if (CanClose)
                    Close();
                args.Handled = true;
                return;
            }

            if (CanResize && x >= Bounds.Width - 14 && y >= Bounds.Height - 14)
                _resizing = true;
            else if (CanMove && y < VisibleTitlebarHeight)
                _moving = true;
            else
                return;
            _start = p;
            _original = new Vector2(Bounds.X, Bounds.Y);
            _startSize = Bounds.Size;
            context.CapturePointer(this);
            args.Handled = true;
        }
        else if (e.Type == ControlInputEventType.PointerMove && (_moving || _resizing))
        {
            Vector2 delta = p - _start;
            if (_moving)
            {
                Position = new Vector2(float.Clamp(_original.X + delta.X, 0, float.Max(0, (Workspace?.Size.Width ?? float.MaxValue) - Bounds.Width)), float.Clamp(_original.Y + delta.Y, 0, float.Max(0, (Workspace?.Size.Height ?? float.MaxValue) - Bounds.Height)));
            }
            else
            {
                SizeToContent = WindowSizing.Manual;
                Width = float.Max(MinWidth, _startSize.Width + delta.X);
                Height = float.Max(MinHeight, _startSize.Height + delta.Y);
                Position = _original;
            }

            args.Handled = true;
        }
        else if (e.Type == ControlInputEventType.PointerUp && e.Button == MouseButton.Left && (_moving || _resizing))
        {
            _moving = false;
            _resizing = false;
            context.ReleasePointer(this);
            args.Handled = true;
        }
    }

    /// <inheritdoc/>
    protected override void OnInteractionCancelled()
    {
        base.OnInteractionCancelled();
        _moving = false;
        _resizing = false;
    }

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        base.OnDraw(context);
        if (VisibleTitlebarHeight > 0)
        {
            var titlebar = new Bounds2(0, 0, Bounds.Width, VisibleTitlebarHeight);

            if (_styleTitlebarBackground.Value is not null || !context.DrawSkinPart(this, "Titlebar", titlebar))
                context.FillRectangle(titlebar, TitlebarBackground);

            var font = _titleFont ?? GetFont(context);
            Bounds2 hit = CloseButtonBounds;
            float titleLeft = TitlePadding.Left;
            float titleRight = Bounds.Width - TitlePadding.Right;

            if (HasCloseButton)
            {
                if (CloseButtonPlacement == ClosePlacement.Left)
                    titleLeft = float.Max(titleLeft, hit.Right - Bounds.X + CloseButtonMargin.Right + TitlePadding.Left);
                else
                    titleRight = float.Min(titleRight, hit.X - Bounds.X - CloseButtonMargin.Left - TitlePadding.Right);
            }

            var titleArea = new Bounds2(titleLeft, TitlePadding.Top, float.Max(0, titleRight - titleLeft), float.Max(0, VisibleTitlebarHeight - TitlePadding.Vertical));
            using (context.PushClipScope(titleArea))
            {
                var position = new Vector2(titleArea.X + TitleOffset(titleArea.Width - _titleSize.Width, TitleHorizontalAlignment),
                    titleArea.Y + TitleOffset(titleArea.Height - _titleSize.Height, TitleVerticalAlignment));
                context.DrawText(font, Title, position, TitlebarForeground);
            }

            if (HasCloseButton && hit.Width > 0 && hit.Height > 0)
            {
                var close = new Bounds2(hit.X - Bounds.X, hit.Y - Bounds.Y, hit.Width, hit.Height);
                float size = float.Min(CloseButtonIconSize, float.Min(close.Width, close.Height));
                var glyph = new Bounds2(close.X + (close.Width - size) * .5f, close.Y + (close.Height - size) * .5f, size, size);
                bool enabled = CanClose && IsAvailable();
                bool hover = enabled && Workspace is not null && Contains(hit, Workspace.PointerPosition.X, Workspace.PointerPosition.Y);
                string state = !enabled ? "Disabled" : hover ? "Hover" : "Normal";
                if (CloseButtonStyle.Length == 0 || !context.DrawSkinStylePart(CloseButtonStyle, "CloseButton", close, state))
                    context.DrawSkinPart(this, "CloseButton", close, state);
                Brush color = enabled ? Foreground : DisabledForeground;
                Color glyphTint = enabled ? Color.White : Color.White * .4f;

                if (size > 0 && (CloseButtonStyle.Length == 0 || !context.DrawSkinStylePart(CloseButtonStyle, "CloseGlyph", glyph, state, glyphTint)) &&
                    !context.DrawSkinPart(this, "CloseGlyph", glyph, state, glyphTint))
                {
                    float inset = size * .2f;
                    context.DrawLine(new Vector2(glyph.X + inset, glyph.Y + inset), new Vector2(glyph.Right - inset, glyph.Bottom - inset), color, 1.5f);
                    context.DrawLine(new Vector2(glyph.Right - inset, glyph.Y + inset), new Vector2(glyph.X + inset, glyph.Bottom - inset), color, 1.5f);
                }
            }
        }

        if (CanResize)
        {
            context.DrawSkinPart(this, "ResizeGrip", new Bounds2(Bounds.Width - 20, Bounds.Height - 20, 20, 20));
        }
    }

    /// <summary>Collects the effective brushes used by this control's visual presentation.</summary>
    /// <param name="brushes">The reference-identity set receiving non-null brushes.</param>
    protected override void CollectVisualBrushes(HashSet<Brush> brushes)
    {
        base.CollectVisualBrushes(brushes);
        brushes.Add(TitlebarBackground);
        brushes.Add(TitlebarForeground);
        brushes.Add(Shadow);
        if (CloseButtonStyle.Length > 0)
        {
            CollectSkinStyleBrushes(CloseButtonStyle, brushes, "CloseButton");
            CollectSkinStyleBrushes(CloseButtonStyle, brushes, "CloseGlyph");
        }
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(PropertyChangedEventArgs notification)
    {
        if (notification.PropertyName == nameof(CloseButtonStyle))
            RefreshVisualBrushes();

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
                case nameof(ShowTitlebar):
                    if (_styleShowTitlebar.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(ShowTitlebarChangedArgs);
                    break;
                case nameof(TitleHorizontalAlignment):
                    if (_styleTitleHorizontalAlignment.Apply(Converters.Convert<LayoutAlignment>("LayoutAlignment", entry.Value)))
                        NotifyPropertyChanged(TitleHorizontalAlignmentChangedArgs);
                    break;
                case nameof(TitleVerticalAlignment):
                    if (_styleTitleVerticalAlignment.Apply(Converters.Convert<LayoutAlignment>("LayoutAlignment", entry.Value)))
                        NotifyPropertyChanged(TitleVerticalAlignmentChangedArgs);
                    break;
                case nameof(TitlePadding):
                    if (_styleTitlePadding.Apply(Converters.Convert<Insets2>("Insets2", entry.Value)))
                        NotifyPropertyChanged(TitlePaddingChangedArgs);
                    break;
                case nameof(TitlebarBackground):
                    if (_styleTitlebarBackground.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(TitlebarBackgroundChangedArgs);
                    break;
                case nameof(TitlebarForeground):
                    if (_styleTitlebarForeground.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(TitlebarForegroundChangedArgs);
                    break;
                case nameof(CloseButtonWidth):
                    if (_styleCloseButtonWidth.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(CloseButtonWidthChangedArgs);
                    break;
                case nameof(CloseButtonHeight):
                    if (_styleCloseButtonHeight.Apply(Converters.Convert<float?>("NullableSingle", entry.Value)))
                        NotifyPropertyChanged(CloseButtonHeightChangedArgs);
                    break;
                case nameof(CloseButtonMargin):
                    if (_styleCloseButtonMargin.Apply(Converters.Convert<Insets2>("Insets2", entry.Value)))
                        NotifyPropertyChanged(CloseButtonMarginChangedArgs);
                    break;
                case nameof(CloseButtonIconSize):
                    if (_styleCloseButtonIconSize.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(CloseButtonIconSizeChangedArgs);
                    break;
                case nameof(ShowShadow):
                    if (_styleShowShadow.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(ShowShadowChangedArgs);
                    break;
                case nameof(Shadow):
                    if (_styleShadow.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(ShadowChangedArgs);
                    break;
                case nameof(ShadowOpacity):
                    if (_styleShadowOpacity.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ShadowOpacityChangedArgs);
                    break;
                case nameof(ShadowSize):
                    if (_styleShadowSize.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ShadowSizeChangedArgs);
                    break;
                case nameof(ShadowOffset):
                    if (_styleShadowOffset.Apply(Converters.Convert<Vector2>("Vector2", entry.Value)))
                        NotifyPropertyChanged(ShadowOffsetChangedArgs);
                    break;
                case nameof(CloseButtonStyle):
                    if (_styleCloseButtonStyle.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(CloseButtonStyleChangedArgs);
                    break;
                case nameof(TitlebarFontSize):
                    if (_styleTitlebarFontSize.Apply(Converters.Convert<int?>("NullableFontSize", entry.Value)))
                        NotifyPropertyChanged(TitlebarFontSizeChangedArgs);
                    break;
                case nameof(SizeToContent):
                    if (_styleSizeToContent.Apply(Converters.Convert<WindowSizing>("SizeToContent", entry.Value)))
                        NotifyPropertyChanged(SizeToContentArgs);
                    break;
                case nameof(CloseButtonPlacement):
                    if (_styleCloseButtonPlacement.Apply(Converters.Convert<ClosePlacement>("CloseButtonPlacement", entry.Value)))
                        NotifyPropertyChanged(CloseButtonPlacementArgs);
                    break;
                case nameof(ShowCloseButton):
                    if (_styleShowCloseButton.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(ShowCloseButtonArgs);
                    break;
                case nameof(Title):
                    if (_styleTitle.Apply(Converters.Convert<string>("String", entry.Value)))
                        NotifyPropertyChanged(TitleChangedArgs);
                    break;
                case nameof(Position):
                    if (_stylePosition.Apply(Converters.Convert<Vector2?>("NullableVector2", entry.Value)))
                        NotifyPropertyChanged(PositionChangedArgs);
                    break;
                case nameof(CanResize):
                    if (_styleCanResize.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(CanResizeChangedArgs);
                    break;
                case nameof(CanMove):
                    if (_styleCanMove.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(CanMoveChangedArgs);
                    break;
                case nameof(CanClose):
                    if (_styleCanClose.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(CanCloseChangedArgs);
                    break;
                case nameof(TitlebarHeight):
                    if (_styleTitlebarHeight.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(TitlebarHeightChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        return property switch
        {
            nameof(ShowTitlebar) => _styleShowTitlebar.HasLocalValue,
            nameof(TitleHorizontalAlignment) => _styleTitleHorizontalAlignment.HasLocalValue,
            nameof(TitleVerticalAlignment) => _styleTitleVerticalAlignment.HasLocalValue,
            nameof(TitlePadding) => _styleTitlePadding.HasLocalValue,
            nameof(TitlebarBackground) => _styleTitlebarBackground.HasLocalValue,
            nameof(TitlebarForeground) => _styleTitlebarForeground.HasLocalValue,
            nameof(CloseButtonWidth) => _styleCloseButtonWidth.HasLocalValue,
            nameof(CloseButtonHeight) => _styleCloseButtonHeight.HasLocalValue,
            nameof(CloseButtonMargin) => _styleCloseButtonMargin.HasLocalValue,
            nameof(CloseButtonIconSize) => _styleCloseButtonIconSize.HasLocalValue,
            nameof(ShowShadow) => _styleShowShadow.HasLocalValue,
            nameof(Shadow) => _styleShadow.HasLocalValue,
            nameof(ShadowOpacity) => _styleShadowOpacity.HasLocalValue,
            nameof(ShadowSize) => _styleShadowSize.HasLocalValue,
            nameof(ShadowOffset) => _styleShadowOffset.HasLocalValue,
            nameof(CloseButtonStyle) => _styleCloseButtonStyle.HasLocalValue,
            nameof(TitlebarFontSize) => _styleTitlebarFontSize.HasLocalValue,
            nameof(SizeToContent) => _styleSizeToContent.HasLocalValue,
            nameof(CloseButtonPlacement) => _styleCloseButtonPlacement.HasLocalValue,
            nameof(ShowCloseButton) => _styleShowCloseButton.HasLocalValue,
            nameof(Title) => _styleTitle.HasLocalValue,
            nameof(Position) => _stylePosition.HasLocalValue,
            nameof(CanResize) => _styleCanResize.HasLocalValue,
            nameof(CanMove) => _styleCanMove.HasLocalValue,
            nameof(CanClose) => _styleCanClose.HasLocalValue,
            nameof(TitlebarHeight) => _styleTitlebarHeight.HasLocalValue,
            _ => base.IsStyleLocal(property)};
    }

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(ShowTitlebar):
                if (_styleShowTitlebar.ClearLocal())
                    NotifyPropertyChanged(ShowTitlebarChangedArgs);
                return;
            case nameof(TitleHorizontalAlignment):
                if (_styleTitleHorizontalAlignment.ClearLocal())
                    NotifyPropertyChanged(TitleHorizontalAlignmentChangedArgs);
                return;
            case nameof(TitleVerticalAlignment):
                if (_styleTitleVerticalAlignment.ClearLocal())
                    NotifyPropertyChanged(TitleVerticalAlignmentChangedArgs);
                return;
            case nameof(TitlePadding):
                if (_styleTitlePadding.ClearLocal())
                    NotifyPropertyChanged(TitlePaddingChangedArgs);
                return;
            case nameof(TitlebarBackground):
                if (_styleTitlebarBackground.ClearLocal())
                    NotifyBrushChanged(TitlebarBackgroundChangedArgs);
                return;
            case nameof(TitlebarForeground):
                if (_styleTitlebarForeground.ClearLocal())
                    NotifyBrushChanged(TitlebarForegroundChangedArgs);
                return;
            case nameof(CloseButtonWidth):
                if (_styleCloseButtonWidth.ClearLocal())
                    NotifyPropertyChanged(CloseButtonWidthChangedArgs);
                return;
            case nameof(CloseButtonHeight):
                if (_styleCloseButtonHeight.ClearLocal())
                    NotifyPropertyChanged(CloseButtonHeightChangedArgs);
                return;
            case nameof(CloseButtonMargin):
                if (_styleCloseButtonMargin.ClearLocal())
                    NotifyPropertyChanged(CloseButtonMarginChangedArgs);
                return;
            case nameof(CloseButtonIconSize):
                if (_styleCloseButtonIconSize.ClearLocal())
                    NotifyPropertyChanged(CloseButtonIconSizeChangedArgs);
                return;
            case nameof(ShowShadow):
                if (_styleShowShadow.ClearLocal())
                    NotifyPropertyChanged(ShowShadowChangedArgs);
                return;
            case nameof(Shadow):
                if (_styleShadow.ClearLocal())
                    NotifyBrushChanged(ShadowChangedArgs);
                return;
            case nameof(ShadowOpacity):
                if (_styleShadowOpacity.ClearLocal())
                    NotifyPropertyChanged(ShadowOpacityChangedArgs);
                return;
            case nameof(ShadowSize):
                if (_styleShadowSize.ClearLocal())
                    NotifyPropertyChanged(ShadowSizeChangedArgs);
                return;
            case nameof(ShadowOffset):
                if (_styleShadowOffset.ClearLocal())
                    NotifyPropertyChanged(ShadowOffsetChangedArgs);
                return;
            case nameof(CloseButtonStyle):
                if (_styleCloseButtonStyle.ClearLocal())
                    NotifyPropertyChanged(CloseButtonStyleChangedArgs);
                return;
            case nameof(TitlebarFontSize):
                if (_styleTitlebarFontSize.ClearLocal())
                    NotifyPropertyChanged(TitlebarFontSizeChangedArgs);
                return;
            case nameof(SizeToContent):
                if (_styleSizeToContent.ClearLocal())
                    NotifyPropertyChanged(SizeToContentArgs);
                return;
            case nameof(CloseButtonPlacement):
                if (_styleCloseButtonPlacement.ClearLocal())
                    NotifyPropertyChanged(CloseButtonPlacementArgs);
                return;
            case nameof(ShowCloseButton):
                if (_styleShowCloseButton.ClearLocal())
                    NotifyPropertyChanged(ShowCloseButtonArgs);
                return;
            case nameof(Title):
                if (_styleTitle.ClearLocal())
                    NotifyPropertyChanged(TitleChangedArgs);
                return;
            case nameof(Position):
                if (_stylePosition.ClearLocal())
                    NotifyPropertyChanged(PositionChangedArgs);
                return;
            case nameof(CanResize):
                if (_styleCanResize.ClearLocal())
                    NotifyPropertyChanged(CanResizeChangedArgs);
                return;
            case nameof(CanMove):
                if (_styleCanMove.ClearLocal())
                    NotifyPropertyChanged(CanMoveChangedArgs);
                return;
            case nameof(CanClose):
                if (_styleCanClose.ClearLocal())
                    NotifyPropertyChanged(CanCloseChangedArgs);
                return;
            case nameof(TitlebarHeight):
                if (_styleTitlebarHeight.ClearLocal())
                    NotifyPropertyChanged(TitlebarHeightChangedArgs);
                return;
            default:
                base.ResetStyleProperty(property);
                return;
        }
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();

        if (_styleCloseButtonStyle.BeginStyle(string.Empty))
            NotifyPropertyChanged(CloseButtonStyleChangedArgs);

        if (_styleTitlebarFontSize.BeginStyle(null))
            NotifyPropertyChanged(TitlebarFontSizeChangedArgs);

        if (_styleShowTitlebar.BeginStyle(true))
            NotifyPropertyChanged(ShowTitlebarChangedArgs);

        if (_styleTitleHorizontalAlignment.BeginStyle(LayoutAlignment.Start))
            NotifyPropertyChanged(TitleHorizontalAlignmentChangedArgs);

        if (_styleTitleVerticalAlignment.BeginStyle(LayoutAlignment.Center))
            NotifyPropertyChanged(TitleVerticalAlignmentChangedArgs);

        if (_styleTitlePadding.BeginStyle(new Insets2(12, 0)))
            NotifyPropertyChanged(TitlePaddingChangedArgs);

        if (_styleTitlebarBackground.BeginStyle(null))
            NotifyBrushChanged(TitlebarBackgroundChangedArgs);

        if (_styleTitlebarForeground.BeginStyle(null))
            NotifyBrushChanged(TitlebarForegroundChangedArgs);

        if (_styleCloseButtonWidth.BeginStyle(32f))
            NotifyPropertyChanged(CloseButtonWidthChangedArgs);

        if (_styleCloseButtonHeight.BeginStyle(null))
            NotifyPropertyChanged(CloseButtonHeightChangedArgs);

        if (_styleCloseButtonMargin.BeginStyle(Insets2.Zero))
            NotifyPropertyChanged(CloseButtonMarginChangedArgs);

        if (_styleCloseButtonIconSize.BeginStyle(16f))
            NotifyPropertyChanged(CloseButtonIconSizeChangedArgs);

        if (_styleShowShadow.BeginStyle(true))
            NotifyPropertyChanged(ShowShadowChangedArgs);

        if (_styleShadow.BeginStyle(Color.Black.ToBrush()))
            NotifyBrushChanged(ShadowChangedArgs);

        if (_styleShadowOpacity.BeginStyle(1f))
            NotifyPropertyChanged(ShadowOpacityChangedArgs);

        if (_styleShadowSize.BeginStyle(8f))
            NotifyPropertyChanged(ShadowSizeChangedArgs);

        if (_styleShadowOffset.BeginStyle(Vector2.Zero))
            NotifyPropertyChanged(ShadowOffsetChangedArgs);
        if (_styleSizeToContent.BeginStyle(WindowSizing.Manual))
            NotifyPropertyChanged(SizeToContentArgs);
        if (_styleCloseButtonPlacement.BeginStyle(ClosePlacement.Right))
            NotifyPropertyChanged(CloseButtonPlacementArgs);
        if (_styleShowCloseButton.BeginStyle(true))
            NotifyPropertyChanged(ShowCloseButtonArgs);
        if (_styleTitle.BeginStyle(string.Empty))
            NotifyPropertyChanged(TitleChangedArgs);
        if (_stylePosition.BeginStyle(null))
            NotifyPropertyChanged(PositionChangedArgs);
        if (_styleCanResize.BeginStyle(true))
            NotifyPropertyChanged(CanResizeChangedArgs);
        if (_styleCanMove.BeginStyle(true))
            NotifyPropertyChanged(CanMoveChangedArgs);
        if (_styleCanClose.BeginStyle(true))
            NotifyPropertyChanged(CanCloseChangedArgs);
        if (_styleTitlebarHeight.BeginStyle(36f))
            NotifyPropertyChanged(TitlebarHeightChangedArgs);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();

        if (_styleCloseButtonStyle.CommitStyle())
            NotifyPropertyChanged(CloseButtonStyleChangedArgs);

        if (_styleTitlebarFontSize.CommitStyle())
            NotifyPropertyChanged(TitlebarFontSizeChangedArgs);

        if (_styleShowTitlebar.CommitStyle())
            NotifyPropertyChanged(ShowTitlebarChangedArgs);

        if (_styleTitleHorizontalAlignment.CommitStyle())
            NotifyPropertyChanged(TitleHorizontalAlignmentChangedArgs);

        if (_styleTitleVerticalAlignment.CommitStyle())
            NotifyPropertyChanged(TitleVerticalAlignmentChangedArgs);

        if (_styleTitlePadding.CommitStyle())
            NotifyPropertyChanged(TitlePaddingChangedArgs);

        if (_styleTitlebarBackground.CommitStyle())
            NotifyBrushChanged(TitlebarBackgroundChangedArgs);

        if (_styleTitlebarForeground.CommitStyle())
            NotifyBrushChanged(TitlebarForegroundChangedArgs);

        if (_styleCloseButtonWidth.CommitStyle())
            NotifyPropertyChanged(CloseButtonWidthChangedArgs);

        if (_styleCloseButtonHeight.CommitStyle())
            NotifyPropertyChanged(CloseButtonHeightChangedArgs);

        if (_styleCloseButtonMargin.CommitStyle())
            NotifyPropertyChanged(CloseButtonMarginChangedArgs);

        if (_styleCloseButtonIconSize.CommitStyle())
            NotifyPropertyChanged(CloseButtonIconSizeChangedArgs);

        if (_styleShowShadow.CommitStyle())
            NotifyPropertyChanged(ShowShadowChangedArgs);

        if (_styleShadow.CommitStyle())
            NotifyBrushChanged(ShadowChangedArgs);

        if (_styleShadowOpacity.CommitStyle())
            NotifyPropertyChanged(ShadowOpacityChangedArgs);

        if (_styleShadowSize.CommitStyle())
            NotifyPropertyChanged(ShadowSizeChangedArgs);

        if (_styleShadowOffset.CommitStyle())
            NotifyPropertyChanged(ShadowOffsetChangedArgs);
        if (_styleSizeToContent.CommitStyle())
            NotifyPropertyChanged(SizeToContentArgs);
        if (_styleCloseButtonPlacement.CommitStyle())
            NotifyPropertyChanged(CloseButtonPlacementArgs);
        if (_styleShowCloseButton.CommitStyle())
            NotifyPropertyChanged(ShowCloseButtonArgs);
        if (_styleTitle.CommitStyle())
            NotifyPropertyChanged(TitleChangedArgs);
        if (_stylePosition.CommitStyle())
            NotifyPropertyChanged(PositionChangedArgs);
        if (_styleCanResize.CommitStyle())
            NotifyPropertyChanged(CanResizeChangedArgs);
        if (_styleCanMove.CommitStyle())
            NotifyPropertyChanged(CanMoveChangedArgs);
        if (_styleCanClose.CommitStyle())
            NotifyPropertyChanged(CanCloseChangedArgs);
        if (_styleTitlebarHeight.CommitStyle())
            NotifyPropertyChanged(TitlebarHeightChangedArgs);
    }
}
