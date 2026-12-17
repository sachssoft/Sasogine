using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Input;
using System;
using System.ComponentModel;
using WindowSizing = Sachssoft.Engine.Controls.SizeToContent;
using ClosePlacement = Sachssoft.Engine.Controls.CloseButtonPlacement;

namespace Sachssoft.Engine.Controls;

public partial class Window
{
    /// <summary>Gets whether the width is determined by the content.</summary>
    private bool AutoWidth => SizeToContent is WindowSizing.Width or WindowSizing.WidthAndHeight;

    /// <summary>Gets whether the height is determined by the content.</summary>
    private bool AutoHeight => SizeToContent is WindowSizing.Height or WindowSizing.WidthAndHeight;

    /// <summary>Gets whether the title bar displays a close button.</summary>
    private bool HasCloseButton => ShowCloseButton && CanClose && VisibleTitlebarHeight > 0;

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

    /// <summary>Gets or sets whether to display the close button. CanClose must also be true; hiding the button does not block programmatic closing.</summary>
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

    /// <summary>Gets or sets whether the visible close button accepts pointer input. False keeps a disabled button visible and does not block programmatic closing.</summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsCloseButtonEnabled
    {
        get => _styleIsCloseButtonEnabled.Value;
        set
        {
            VerifyTreeMutation();
            if (_styleIsCloseButtonEnabled.SetLocal(value))
                NotifyPropertyChanged(IsCloseButtonEnabledArgs);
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
    public Color TitlebarBackground
    {
        get => _styleTitlebarBackground.Value ?? new Color(36, 46, 62);
        set
        {
            VerifyTreeMutation();

            if (_styleTitlebarBackground.SetLocal(value))
                NotifyPropertyChanged(TitlebarBackgroundChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the title color, defaulting to the inherited text color.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Color TitlebarTextColor
    {
        get => _styleTitlebarTextColor.Value ?? TextColor;
        set
        {
            VerifyTreeMutation();

            if (_styleTitlebarTextColor.SetLocal(value))
                NotifyPropertyChanged(TitlebarTextColorChangedArgs);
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
    public Color ShadowColor
    {
        get => _styleShadowColor.Value;
        set
        {
            VerifyTreeMutation();

            if (_styleShadowColor.SetLocal(value))
                NotifyPropertyChanged(ShadowColorChangedArgs);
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
    /// Gets or sets whether closing through the title-bar button is allowed. Programmatic closing is unaffected.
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
}
