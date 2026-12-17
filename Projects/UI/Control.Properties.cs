using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using Sachssoft.Engine.Graphics.Text;
using System;

namespace Sachssoft.Engine.Controls;

public abstract partial class Control
{
    /// <summary>Gets or sets whether the focus overlay is drawn without changing keyboard focus behavior.</summary>
    [StyleProperty(Category = "Appearance")]
    public bool ShowFocusVisual
    {
        get => _styleShowFocusVisual.Value;
        set
        {
            if (_styleShowFocusVisual.SetLocal(value))
                NotifyPropertyChanged(ShowFocusVisualChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the central style ID; empty uses this control's default style.
    /// </summary>
    public string StyleId
    {
        get => _styleId;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            SetNotify(ref _styleId, value, StyleIdChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets an application-owned identifier.
    /// </summary>
    public string? Id
    {
        get;
        set;
    }

    /// <summary>Gets or sets the registry supplied by the factory for a detached control.</summary>
    internal UIRegistry? FactoryRegistry
    {
        get;
        set;
    }

    /// <summary>
    /// Gets or sets tooltip text on any control, including scroll viewers.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public string ToolTip
    {
        get => ConfigToolTip;
        set => ConfigToolTip = value;
    }

    /// <summary>
    /// Gets or sets tooltip content reserved by a stable tooltip presenter.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public Control? ToolTipContent
    {
        get => ConfigToolTipContent;
        set => ConfigToolTipContent = value;
    }

    /// <summary>
    /// Gets the effective IsVisible value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public bool IsVisible
    {
        get => ConfigIsVisible;
        set => ConfigIsVisible = value;
    }

    /// <summary>
    /// Gets the effective IsEnabled value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public virtual bool IsEnabled
    {
        get => ConfigIsEnabled;
        set => ConfigIsEnabled = value;
    }

    /// <summary>
    /// Gets the effective IsHitTestVisible value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsHitTestVisible
    {
        get => ConfigIsHitTestVisible;
        set => ConfigIsHitTestVisible = value;
    }

    /// <summary>
    /// Gets the effective IsFocusable value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public bool IsFocusable
    {
        get => ConfigIsFocusable;
        set => ConfigIsFocusable = value;
    }

    /// <summary>
    /// Gets the effective ZIndex value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public int ZIndex
    {
        get => ConfigZIndex;
        set => ConfigZIndex = value;
    }

    /// <summary>
    /// Gets the effective TabIndex value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public int TabIndex
    {
        get => ConfigTabIndex;
        set => ConfigTabIndex = value;
    }

    /// <summary>
    /// Gets the effective Width value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float? Width
    {
        get => ConfigWidth;
        set => ConfigWidth = value;
    }

    /// <summary>
    /// Gets the effective Height value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float? Height
    {
        get => ConfigHeight;
        set => ConfigHeight = value;
    }

    /// <summary>
    /// Gets the effective Margin value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Layout", Unit = "px")]
    public Insets2 Margin
    {
        get => ConfigMargin;
        set => ConfigMargin = value;
    }

    /// <summary>
    /// Gets the effective Padding value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Layout", Unit = "px")]
    public Insets2 Padding
    {
        get => ConfigPadding;
        set => ConfigPadding = value;
    }

    /// <summary>
    /// Gets the effective HorizontalAlignment value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public LayoutAlignment HorizontalAlignment
    {
        get => ConfigHorizontalAlignment;
        set => ConfigHorizontalAlignment = value;
    }

    /// <summary>
    /// Gets the effective VerticalAlignment value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Layout")]
    public LayoutAlignment VerticalAlignment
    {
        get => ConfigVerticalAlignment;
        set => ConfigVerticalAlignment = value;
    }

    /// <summary>
    /// Gets the effective Opacity value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Appearance", Min = 0, Max = 1, Step = 0.01, Format = "P0")]
    public float Opacity
    {
        get => ConfigOpacity;
        set => ConfigOpacity = value;
    }

    /// <summary>
    /// Gets the effective Background value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Color Background
    {
        get => ConfigBackground;
        set => ConfigBackground = value;
    }

    /// <summary>
    /// Gets the effective BorderColor value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Color BorderColor
    {
        get => ConfigBorderColor;
        set => ConfigBorderColor = value;
    }

    /// <summary>
    /// Gets the effective BorderThickness value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Appearance", Min = 0, Step = 1, Unit = "px")]
    public float BorderThickness
    {
        get => ConfigBorderThickness;
        set => ConfigBorderThickness = value;
    }

    /// <summary>
    /// Gets the owning container, including reservations awaiting a layout boundary.
    /// </summary>
    public ContainerControl? Parent
    {
        get;
        internal set;
    }

    /// <summary>Gets or sets the data item presented by this control.</summary>
    /// <remarks>Item hosts set this property on the presentation root when a container is recycled.</remarks>
    public object? DataContext
    {
        get => _dataContext;
        set
        {
            if (ReferenceEquals(_dataContext, value))
                return;
            _dataContext = value;
            NotifyPropertyChanged(DataContextChangedArgs);
        }
    }

    /// <summary>Gets or sets the parent in the committed traversal tree.</summary>
    internal ContainerControl? CommittedParent
    {
        get;
        set;
    }

    /// <summary>Gets whether the data item presented by this control is selected by its items host.</summary>
    public bool IsItemSelected
    {
        get => _isItemSelected;
        internal set => SetNotify(ref _isItemSelected, value, ItemSelectedArgs);
    }

    /// <summary>Gets or sets the logical ownership revision used to reject stale tree mutations.</summary>
    internal uint OwnershipRevision
    {
        get;
        set;
    }

    /// <summary>Gets or sets the ownership revision of the committed parent relationship.</summary>
    internal uint CommittedOwnershipRevision
    {
        get;
        set;
    }

    /// <summary>Gets or sets the workspace that has reserved this control as a root.</summary>
    internal Workspace? RootOwner
    {
        get;
        set;
    }

    /// <summary>
    /// Gets the workspace that currently owns this control.
    /// </summary>
    public Workspace? Workspace
    {
        get => _workspace;
        internal set
        {
            if (ReferenceEquals(_workspace, value))
                return;
            if (_workspace is not null)
                OnDetached();
            _workspace = value;
            _measureInvalidationEpoch = 0;
            _arrangeInvalidationEpoch = 0;
            _visualInvalidationEpoch = 0;
            _appliedRevision = -1;
            if (_workspace is not null)
                OnAttached();
        }
    }

    /// <summary>
    /// Gets measured size including margin.
    /// </summary>
    public Size2 DesiredSize
    {
        get;
        private set;
    }

    /// <summary>
    /// Gets arranged bounds in root logical coordinates.
    /// </summary>
    public Bounds2 Bounds
    {
        get;
        private set;
    }

    /// <summary>
    /// Gets whether the control currently owns keyboard focus.
    /// </summary>
    public bool IsFocused => Workspace?.FocusedControl == this;

    /// <summary>
    /// Gets whether the pointer is over this control or its descendants.
    /// </summary>
    public bool IsPointerOver
    {
        get => _isPointerOver;
        internal set
        {
            if (SetNotify(ref _isPointerOver, value, PointerOverArgs))
                NotifyPropertyChanged(HoveredArgs);
        }
    }

    /// <summary>
    /// Gets whether the pointer is over this control or its descendants.
    /// </summary>
    public bool IsHovered => _isPointerOver;

    /// <summary>
    /// Gets the standard style name for renderer parts, or null for a control without an implicit style.
    /// </summary>
    internal string? StandardStyleName => DefaultStyleName;

    /// <summary>Gets whether the last successful measurement remains valid for its existing constraints and resolved font.</summary>
    internal bool HasValidMeasure => !_measureDirty && _measureFontRevision == _fontResolutionRevision;

    /// <summary>Gets the revision of this control's appearance or descendant presentation for renderer cache tracking.</summary>
    internal ulong VisualRevision => _visualRevision;

    /// <summary>
    /// Gets or sets the minimum logical width.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float MinWidth
    {
        get => ConfigMinWidth;
        set => ConfigMinWidth = value;
    }

    /// <summary>
    /// Gets or sets the minimum logical height.
    /// </summary>
    [StyleProperty(Category = "Layout", Min = 0, Step = 1, Unit = "px")]
    public float MinHeight
    {
        get => ConfigMinHeight;
        set => ConfigMinHeight = value;
    }

    /// <summary>
    /// Chooses the skin focus state for the control.
    /// </summary>
    protected virtual string FocusVisualState => "Focused";

    /// <summary>
    /// Gets whether the focus overlay may use an atlas skin part instead of a solid outline.
    /// </summary>
    protected virtual bool UseSkinFocus => true;

    /// <summary>
    /// Gets or locally overrides the styled is visible value.
    /// </summary>
    internal bool ConfigIsVisible
    {
        get => _styleIsVisible.Value;
        set
        {
            if (_styleIsVisible.SetLocal(value))
                NotifyPropertyChanged(IsVisibleChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled is enabled value.
    /// </summary>
    internal bool ConfigIsEnabled
    {
        get => _styleIsEnabled.Value;
        set
        {
            if (_styleIsEnabled.SetLocal(value))
                NotifyPropertyChanged(IsEnabledChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled is hit test visible value.
    /// </summary>
    internal bool ConfigIsHitTestVisible
    {
        get => _styleIsHitTestVisible.Value;
        set
        {
            if (_styleIsHitTestVisible.SetLocal(value))
                NotifyPropertyChanged(IsHitTestVisibleChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled is focusable value.
    /// </summary>
    internal bool ConfigIsFocusable
    {
        get => _styleIsFocusable.Value;
        set
        {
            if (_styleIsFocusable.SetLocal(value))
                NotifyPropertyChanged(IsFocusableChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled Z-index value.
    /// </summary>
    internal int ConfigZIndex
    {
        get => _styleZIndex.Value;
        set
        {
            if (_styleZIndex.SetLocal(value))
                NotifyPropertyChanged(ZIndexChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled tab index value.
    /// </summary>
    internal int ConfigTabIndex
    {
        get => _styleTabIndex.Value;
        set
        {
            if (_styleTabIndex.SetLocal(value))
                NotifyPropertyChanged(TabIndexChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled width value.
    /// </summary>
    internal float? ConfigWidth
    {
        get => _styleWidth.Value;
        set
        {
            if (_styleWidth.SetLocal(value))
                NotifyPropertyChanged(WidthChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled height value.
    /// </summary>
    internal float? ConfigHeight
    {
        get => _styleHeight.Value;
        set
        {
            if (_styleHeight.SetLocal(value))
                NotifyPropertyChanged(HeightChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled margin value.
    /// </summary>
    internal Insets2 ConfigMargin
    {
        get => _styleMargin.Value;
        set
        {
            if (_styleMargin.SetLocal(value, Insets2EqualityComparer.Instance))
                NotifyPropertyChanged(MarginChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled padding value.
    /// </summary>
    internal Insets2 ConfigPadding
    {
        get => _stylePadding.Value;
        set
        {
            if (_stylePadding.SetLocal(value, Insets2EqualityComparer.Instance))
                NotifyPropertyChanged(PaddingChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled horizontal alignment value.
    /// </summary>
    internal LayoutAlignment ConfigHorizontalAlignment
    {
        get => _styleHorizontalAlignment.Value;
        set
        {
            if (_styleHorizontalAlignment.SetLocal(value))
                NotifyPropertyChanged(HorizontalAlignmentChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled vertical alignment value.
    /// </summary>
    internal LayoutAlignment ConfigVerticalAlignment
    {
        get => _styleVerticalAlignment.Value;
        set
        {
            if (_styleVerticalAlignment.SetLocal(value))
                NotifyPropertyChanged(VerticalAlignmentChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled opacity value.
    /// </summary>
    internal float ConfigOpacity
    {
        get => _styleOpacity.Value;
        set
        {
            if (_styleOpacity.SetLocal(value))
                NotifyPropertyChanged(OpacityChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled background value.
    /// </summary>
    internal Color ConfigBackground
    {
        get => _styleBackground.Value;
        set
        {
            if (_styleBackground.SetLocal(value))
                NotifyPropertyChanged(BackgroundChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled border color value.
    /// </summary>
    internal Color ConfigBorderColor
    {
        get => _styleBorderColor.Value;
        set
        {
            if (_styleBorderColor.SetLocal(value))
                NotifyPropertyChanged(BorderColorChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled border thickness value.
    /// </summary>
    internal float ConfigBorderThickness
    {
        get => _styleBorderThickness.Value;
        set
        {
            if (_styleBorderThickness.SetLocal(value))
                NotifyPropertyChanged(BorderThicknessChangedArgs);
        }
    }

    /// <summary>
    /// Gets the font resolved by the last measurement. Null means no measurement has completed.
    /// </summary>
    public IFont? EffectiveFont => _resolvedFont;

    /// <summary>Gets or sets the text rendering mode. Null inherits from the logical parent, overlay owner or workspace.</summary>
    [StyleProperty(Category = "Typography")]
    public FontRenderingMode? FontRenderingMode
    {
        get => _styleFontRenderingMode.Value;
        set
        {
            VerifyTreeMutation();

            if (value is not (null or Sachssoft.Engine.Graphics.Text.FontRenderingMode.Default or Sachssoft.Engine.Graphics.Text.FontRenderingMode.Pixel or Sachssoft.Engine.Graphics.Text.FontRenderingMode.Smooth or Sachssoft.Engine.Graphics.Text.FontRenderingMode.Precise))
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_styleFontRenderingMode.SetLocal(value))
                NotifyPropertyChanged(FontRenderingModeChangedArgs);
        }
    }

    /// <summary>Gets the rendering mode resolved during the last font preparation.</summary>
    public FontRenderingMode EffectiveFontRenderingMode => _fontRequest.RenderingMode ?? Sachssoft.Engine.Graphics.Text.FontRenderingMode.Default;

    /// <summary>
    /// Gets or sets the requested family name; null inherits from the parent.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public string? FontName
    {
        get => _styleFontName.Value;
        set
        {
            VerifyTreeMutation();
            if (value is not null && string.IsNullOrWhiteSpace(value))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleFontName.SetLocal(value))
                NotifyPropertyChanged(FontNameChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the logical font size; null inherits from the parent or default font.
    /// </summary>
    [StyleProperty(Category = "Typography", Min = 1, Step = 1, Unit = "px")]
    public int? FontSize
    {
        get => _styleFontSize.Value;
        set
        {
            VerifyTreeMutation();
            if (value.HasValue && value.Value <= 0)
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleFontSize.SetLocal(value))
                NotifyPropertyChanged(FontSizeChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the requested engine weight; null inherits from the parent.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public FontWeight? FontWeight
    {
        get => _styleFontWeight.Value;
        set
        {
            VerifyTreeMutation();
            if (value.HasValue && value.Value is not (Sachssoft.Engine.Graphics.Text.FontWeight.Normal or Sachssoft.Engine.Graphics.Text.FontWeight.Bold))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleFontWeight.SetLocal(value))
                NotifyPropertyChanged(FontWeightChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the requested engine style; null inherits from the parent.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public FontStyle? FontStyle
    {
        get => _styleFontStyle.Value;
        set
        {
            VerifyTreeMutation();
            if (value.HasValue && value.Value is not (Sachssoft.Engine.Graphics.Text.FontStyle.Normal or Sachssoft.Engine.Graphics.Text.FontStyle.Italic))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_styleFontStyle.SetLocal(value))
                NotifyPropertyChanged(FontStyleChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled font value.
    /// </summary>
    internal IFont? ConfigFont
    {
        get => _styleFont.Value;
        set
        {
            bool wasLocal = _styleFont.HasLocalValue;
            if (_styleFont.SetLocal(value) || !wasLocal && value is not null)
                NotifyPropertyChanged(FontChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets Font; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public IFont? Font
    {
        get => ConfigFont;
        set => ConfigFont = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled text color value.
    /// </summary>
    internal Color ConfigTextColor
    {
        get => _styleTextColor.Value;
        set
        {
            if (_styleTextColor.SetLocal(value))
                NotifyPropertyChanged(TextColorChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets TextColor; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Color TextColor
    {
        get => ConfigTextColor;
        set => ConfigTextColor = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled hover background value.
    /// </summary>
    internal Color ConfigHoverBackground
    {
        get => _styleHoverBackground.Value;
        set
        {
            if (_styleHoverBackground.SetLocal(value))
                NotifyPropertyChanged(HoverBackgroundChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets HoverBackground; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Color HoverBackground
    {
        get => ConfigHoverBackground;
        set => ConfigHoverBackground = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled pressed background value.
    /// </summary>
    internal Color ConfigPressedBackground
    {
        get => _stylePressedBackground.Value;
        set
        {
            if (_stylePressedBackground.SetLocal(value))
                NotifyPropertyChanged(PressedBackgroundChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets PressedBackground; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Color PressedBackground
    {
        get => ConfigPressedBackground;
        set => ConfigPressedBackground = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled disabled background value.
    /// </summary>
    internal Color ConfigDisabledBackground
    {
        get => _styleDisabledBackground.Value;
        set
        {
            if (_styleDisabledBackground.SetLocal(value))
                NotifyPropertyChanged(DisabledBackgroundChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets DisabledBackground; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Color DisabledBackground
    {
        get => ConfigDisabledBackground;
        set => ConfigDisabledBackground = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled focus color value.
    /// </summary>
    internal Color ConfigFocusColor
    {
        get => _styleFocusColor.Value;
        set
        {
            if (_styleFocusColor.SetLocal(value))
                NotifyPropertyChanged(FocusColorChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets FocusColor; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Color FocusColor
    {
        get => ConfigFocusColor;
        set => ConfigFocusColor = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled min width value.
    /// </summary>
    internal float ConfigMinWidth
    {
        get => _styleMinWidth.Value;
        set
        {
            if (_styleMinWidth.SetLocal(value))
                NotifyPropertyChanged(MinWidthChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled min height value.
    /// </summary>
    internal float ConfigMinHeight
    {
        get => _styleMinHeight.Value;
        set
        {
            if (_styleMinHeight.SetLocal(value))
                NotifyPropertyChanged(MinHeightChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled disabled text color value.
    /// </summary>
    internal Color ConfigDisabledTextColor
    {
        get => _styleDisabledTextColor.Value;
        set
        {
            if (_styleDisabledTextColor.SetLocal(value))
                NotifyPropertyChanged(DisabledTextColorChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets DisabledTextColor; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Color DisabledTextColor
    {
        get => ConfigDisabledTextColor;
        set => ConfigDisabledTextColor = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled tooltip value.
    /// </summary>
    internal string ConfigToolTip
    {
        get => _styleToolTip.Value;
        set
        {
            if (_styleToolTip.SetLocal(value))
                NotifyPropertyChanged(ToolTipChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled tooltip content value.
    /// </summary>
    internal Control? ConfigToolTipContent
    {
        get => _styleToolTipContent.Value;
        set
        {
            StyleProperty<Control?> candidate = _styleToolTipContent;
            bool changed = candidate.SetLocal(value);
            CommitToolTipContent(candidate, changed);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled tooltip delay value.
    /// </summary>
    internal float ConfigToolTipDelay
    {
        get => _styleToolTipDelay.Value;
        set
        {
            if (_styleToolTipDelay.SetLocal(value))
                NotifyPropertyChanged(ToolTipDelayChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the delay, in seconds, before a tooltip appears.
    /// </summary>
    [StyleProperty(Category = "Interaction", Unit = "s")]
    public float ToolTipDelay
    {
        get => ConfigToolTipDelay;
        set => ConfigToolTipDelay = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled tooltip duration value.
    /// </summary>
    internal float ConfigToolTipDuration
    {
        get => _styleToolTipDuration.Value;
        set
        {
            if (_styleToolTipDuration.SetLocal(value))
                NotifyPropertyChanged(ToolTipDurationChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the duration, in seconds, for which a tooltip remains visible.
    /// </summary>
    [StyleProperty(Category = "Interaction", Unit = "s")]
    public float ToolTipDuration
    {
        get => ConfigToolTipDuration;
        set => ConfigToolTipDuration = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled tooltip max width value.
    /// </summary>
    internal float ConfigToolTipMaxWidth
    {
        get => _styleToolTipMaxWidth.Value;
        set
        {
            if (_styleToolTipMaxWidth.SetLocal(value))
                NotifyPropertyChanged(ToolTipMaxWidthChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the maximum width of the tooltip.
    /// </summary>
    [StyleProperty(Category = "Interaction", Unit = "px")]
    public float ToolTipMaxWidth
    {
        get => ConfigToolTipMaxWidth;
        set => ConfigToolTipMaxWidth = value;
    }

    /// <summary>
    /// Gets the central standard style ID for this control kind, or null to skip implicit styling.
    /// </summary>
    protected virtual string? DefaultStyleName => nameof(Control);

    /// <summary>
    /// Gets the explicit converters belonging to this control's registry.
    /// </summary>
    protected ValueConverterRegistry Converters => (Workspace?.Registry ?? FactoryRegistry ?? DetachedRegistry).Converters;

    /// <summary>
    /// Gets content bounds.
    /// </summary>
    internal virtual Bounds2 ContentBounds => new(Bounds.X + Padding.Left, Bounds.Y + Padding.Top, MathF.Max(0, Bounds.Width - Padding.Horizontal), MathF.Max(0, Bounds.Height - Padding.Vertical));

    /// <summary>Gets the explicit width used by layout. Derived controls can ignore a configured width for content sizing.</summary>
    protected virtual float? LayoutWidth => Width;

    /// <summary>Gets the explicit height used by layout. Derived controls can ignore a configured height for content sizing.</summary>
    protected virtual float? LayoutHeight => Height;

    /// <summary>
    /// Gets local drawing bounds.
    /// </summary>
    protected Bounds2 LocalBounds => new(0, 0, Bounds.Width, Bounds.Height);

    /// <summary>
    /// Gets whether the control draws its default background, border and focus decoration.
    /// </summary>
    /// <remarks>
    /// Layout containers return false while retaining styles, clipping and child rendering.
    /// Visual controls derived from layouts can override this property to restore decoration.
    /// Custom drawing in an overridden OnDraw method remains available.
    /// </remarks>
    protected virtual bool DrawsDecoration => true;

    /// <summary>
    /// Gets tool tip presenter.
    /// </summary>
    internal ToolTip ToolTipPresenter => _toolTipPresenter ??= new ToolTip();
}
