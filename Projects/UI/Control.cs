using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls.Brushes;
using Sachssoft.Engine.Graphics.Text;
using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// Base of persistent controls with observable properties and separate runtime state.
/// </summary>
/// <remarks>
/// Controls belong to one UI thread. Drawing must not mutate properties or interaction state.
/// </remarks>
public abstract partial class Control : Element
{
    /// <summary>Identifies changes to Background.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs BackgroundChangedArgs = new(nameof(Background));

    /// <summary>Identifies changes to Border.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs BorderChangedArgs = new(nameof(Border));

    /// <summary>Identifies changes to BorderThickness.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs BorderThicknessChangedArgs = new(nameof(BorderThickness));

    /// <summary>Identifies changes to the data item associated with a presentation.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs DataContextChangedArgs = new(nameof(DataContext));

    /// <summary>Identifies changes to DisabledBackground.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs DisabledBackgroundChangedArgs = new(nameof(DisabledBackground));

    /// <summary>Identifies changes to DisabledForeground.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs DisabledForegroundChangedArgs = new(nameof(DisabledForeground));

    /// <summary>Identifies changes to FocusedBorder.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs FocusedBorderChangedArgs = new(nameof(FocusedBorder));

    /// <summary>Identifies changes to IsFocused.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs FocusedArgs = new(nameof(IsFocused));

    /// <summary>Identifies changes to Font.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs FontChangedArgs = new(nameof(Font));

    /// <summary>Identifies changes to FontName.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs FontNameChangedArgs = new(nameof(FontName));

    /// <summary>Identifies changes to the local or styled font rendering mode.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs FontRenderingModeChangedArgs = new(nameof(FontRenderingMode));

    /// <summary>Identifies changes to FontSize.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs FontSizeChangedArgs = new(nameof(FontSize));

    /// <summary>Identifies changes to FontStyle.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs FontStyleChangedArgs = new(nameof(FontStyle));

    /// <summary>Identifies changes to FontWeight.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs FontWeightChangedArgs = new(nameof(FontWeight));

    /// <summary>Identifies changes to Height.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs HeightChangedArgs = new(nameof(Height));

    /// <summary>Identifies changes to HorizontalAlignment.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs HorizontalAlignmentChangedArgs = new(nameof(HorizontalAlignment));

    /// <summary>Identifies changes to HoverBackground.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs HoverBackgroundChangedArgs = new(nameof(HoverBackground));

    /// <summary>Identifies changes to IsHovered.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs HoveredArgs = new(nameof(IsHovered));

    /// <summary>Identifies changes to IsEnabled.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs IsEnabledChangedArgs = new(nameof(IsEnabled));

    /// <summary>Identifies changes to IsFocusable.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs IsFocusableChangedArgs = new(nameof(IsFocusable));

    /// <summary>Identifies changes to IsHitTestVisible.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs IsHitTestVisibleChangedArgs = new(nameof(IsHitTestVisible));

    /// <summary>Identifies changes to IsVisible.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs IsVisibleChangedArgs = new(nameof(IsVisible));

    /// <summary>Identifies changes to IsItemSelected.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ItemSelectedArgs = new(nameof(IsItemSelected));

    /// <summary>Identifies changes to Margin.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MarginChangedArgs = new(nameof(Margin));

    /// <summary>Identifies changes to MinHeight.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MinHeightChangedArgs = new(nameof(MinHeight));

    /// <summary>Identifies changes to MinWidth.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs MinWidthChangedArgs = new(nameof(MinWidth));

    /// <summary>Identifies changes to Opacity.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs OpacityChangedArgs = new(nameof(Opacity));

    /// <summary>Identifies changes to Padding.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs PaddingChangedArgs = new(nameof(Padding));

    /// <summary>Identifies changes to IsPointerOver.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs PointerOverArgs = new(nameof(IsPointerOver));

    /// <summary>Identifies changes to PressedBackground.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs PressedBackgroundChangedArgs = new(nameof(PressedBackground));

    /// <summary>Identifies changes to ShowFocusVisual.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ShowFocusVisualChangedArgs = new(nameof(ShowFocusVisual));

    /// <summary>Identifies changes to StyleId.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs StyleIdChangedArgs = new(nameof(StyleId));

    /// <summary>Identifies changes to TabIndex.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs TabIndexChangedArgs = new(nameof(TabIndex));

    /// <summary>Identifies changes to Foreground.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ForegroundChangedArgs = new(nameof(Foreground));

    /// <summary>Identifies changes to ToolTip.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ToolTipChangedArgs = new(nameof(ToolTip));

    /// <summary>Identifies changes to ToolTipContent.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ToolTipContentChangedArgs = new(nameof(ToolTipContent));

    /// <summary>Identifies changes to ToolTipDelay.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ToolTipDelayChangedArgs = new(nameof(ToolTipDelay));

    /// <summary>Identifies changes to ToolTipDuration.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ToolTipDurationChangedArgs = new(nameof(ToolTipDuration));

    /// <summary>Identifies changes to ToolTipMaxWidth.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ToolTipMaxWidthChangedArgs = new(nameof(ToolTipMaxWidth));

    /// <summary>Identifies changes to VerticalAlignment.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs VerticalAlignmentChangedArgs = new(nameof(VerticalAlignment));

    /// <summary>Identifies changes to Width.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs WidthChangedArgs = new(nameof(Width));

    /// <summary>Identifies changes to ZIndex.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ZIndexChangedArgs = new(nameof(ZIndex));

    /// <summary>Provides styles and converters for controls without a workspace or explicit factory registry.</summary>
    private static readonly UIRegistry DetachedRegistry = new();

    /// <summary>Stores the slot used by the last arrangement pass.</summary>
    private Bounds2 _lastSlot;

    /// <summary>Stores the descriptor and rendering mode used for the last resolved font.</summary>
    private ControlFontRequest _fontRequest;

    /// <summary>Stores the effective brushes subscribed to while attached.</summary>
    private HashSet<Brush>? _observedVisualBrushes;

    /// <summary>Reuses a reference-identity set when effective brushes change.</summary>
    private HashSet<Brush>? _pendingVisualBrushes;

    /// <summary>Stores the fallback font used by the cached measurement.</summary>
    private IFont? _measureFont;

    /// <summary>Stores the fallback font used for the last successful font resolution.</summary>
    private IFont? _resolvedFallback;

    /// <summary>Stores the font resolved for measuring and drawing text.</summary>
    private IFont? _resolvedFont;

    /// <summary>Reuses the same event handler for every observed brush.</summary>
    private PropertyChangedEventHandler? _visualBrushChangedHandler;

    /// <summary>Stores the available size used by the last measurement.</summary>
    private Size2 _lastAvailable;

    /// <summary>Stores the styled or locally assigned background.</summary>
    private StyleProperty<Brush> _styleBackground = new(Color.Transparent.ToBrush());

    /// <summary>Stores the styled or locally assigned border brush.</summary>
    private StyleProperty<Brush> _styleBorder = new(Color.Transparent.ToBrush());

    /// <summary>Stores the styled or locally assigned disabled background.</summary>
    private StyleProperty<Brush> _styleDisabledBackground = new(Color.Transparent.ToBrush());

    /// <summary>Stores the styled or locally assigned disabled foreground.</summary>
    private StyleProperty<Brush> _styleDisabledForeground = new(new Color(97, 113, 133).ToBrush());

    /// <summary>Stores the styled or locally assigned focused border.</summary>
    private StyleProperty<Brush> _styleFocusedBorder = new(Color.Transparent.ToBrush());

    /// <summary>Stores the styled or locally assigned hover background.</summary>
    private StyleProperty<Brush> _styleHoverBackground = new(Color.Transparent.ToBrush());

    /// <summary>Stores the styled or locally assigned pressed background.</summary>
    private StyleProperty<Brush> _stylePressedBackground = new(Color.Transparent.ToBrush());

    /// <summary>Stores the styled or locally assigned foreground.</summary>
    private StyleProperty<Brush> _styleForeground = new(Color.White.ToBrush());

    /// <summary>Stores the styled or locally assigned tool tip content.</summary>
    private StyleProperty<Control?> _styleToolTipContent = new(null);

    /// <summary>Stores the styled and optional local rendering mode.</summary>
    private StyleProperty<FontRenderingMode?> _styleFontRenderingMode = new(null);

    /// <summary>Stores the styled or locally assigned font style.</summary>
    private StyleProperty<FontStyle?> _styleFontStyle = new(null);

    /// <summary>Stores the styled or locally assigned font weight.</summary>
    private StyleProperty<FontWeight?> _styleFontWeight = new(null);

    /// <summary>Stores the styled or locally assigned font.</summary>
    private StyleProperty<IFont?> _styleFont = new(null);

    /// <summary>Stores the styled or locally assigned margin.</summary>
    private StyleProperty<Insets2> _styleMargin = new(Insets2.Zero);

    /// <summary>Stores the styled or locally assigned padding.</summary>
    private StyleProperty<Insets2> _stylePadding = new(Insets2.Zero);

    /// <summary>Stores the styled or locally assigned horizontal alignment.</summary>
    private StyleProperty<LayoutAlignment> _styleHorizontalAlignment = new(LayoutAlignment.Stretch);

    /// <summary>Stores the styled or locally assigned vertical alignment.</summary>
    private StyleProperty<LayoutAlignment> _styleVerticalAlignment = new(LayoutAlignment.Stretch);

    /// <summary>Stores the styled or locally assigned is enabled.</summary>
    private StyleProperty<bool> _styleIsEnabled = new(true);

    /// <summary>Stores the styled or locally assigned is focusable.</summary>
    private StyleProperty<bool> _styleIsFocusable = new(false);

    /// <summary>Stores the styled or locally assigned is hit test visible.</summary>
    private StyleProperty<bool> _styleIsHitTestVisible = new(true);

    /// <summary>Stores the styled or locally assigned is visible.</summary>
    private StyleProperty<bool> _styleIsVisible = new(true);

    /// <summary>Stores the styled or locally assigned show focus visual.</summary>
    private StyleProperty<bool> _styleShowFocusVisual = new(true);

    /// <summary>Stores the styled or locally assigned border thickness.</summary>
    private StyleProperty<float> _styleBorderThickness = new(0f);

    /// <summary>Stores the styled or locally assigned min height.</summary>
    private StyleProperty<float> _styleMinHeight = new(0f);

    /// <summary>Stores the styled or locally assigned min width.</summary>
    private StyleProperty<float> _styleMinWidth = new(0f);

    /// <summary>Stores the styled or locally assigned opacity.</summary>
    private StyleProperty<float> _styleOpacity = new(1f);

    /// <summary>Stores the styled or locally assigned tool tip delay.</summary>
    private StyleProperty<float> _styleToolTipDelay = new(0.5f);

    /// <summary>Stores the styled or locally assigned tool tip duration.</summary>
    private StyleProperty<float> _styleToolTipDuration = new(6f);

    /// <summary>Stores the styled or locally assigned tool tip max width.</summary>
    private StyleProperty<float> _styleToolTipMaxWidth = new(320f);

    /// <summary>Stores the styled or locally assigned height.</summary>
    private StyleProperty<float?> _styleHeight = new(null);

    /// <summary>Stores the styled or locally assigned width.</summary>
    private StyleProperty<float?> _styleWidth = new(null);

    /// <summary>Stores the styled or locally assigned tab index.</summary>
    private StyleProperty<int> _styleTabIndex = new(0);

    /// <summary>Stores the styled or locally assigned z index.</summary>
    private StyleProperty<int> _styleZIndex = new(0);

    /// <summary>Stores the styled or locally assigned font size.</summary>
    private StyleProperty<int?> _styleFontSize = new(null);

    /// <summary>Stores the styled or locally assigned tool tip.</summary>
    private StyleProperty<string> _styleToolTip = new(string.Empty);

    /// <summary>Stores the styled or locally assigned font name.</summary>
    private StyleProperty<string?> _styleFontName = new(null);

    /// <summary>Stores the style registry last applied to this control.</summary>
    private StyleRegistry? _appliedRegistry;

    /// <summary>Retains the lazily created tooltip host.</summary>
    private ToolTip? _toolTipPresenter;

    /// <summary>Stores the workspace used for the last font resolution.</summary>
    private Workspace? _resolvedFontWorkspace;

    /// <summary>Stores the currently attached workspace.</summary>
    private Workspace? _workspace;

    /// <summary>Prevents reentrant application of style chains.</summary>
    private bool _applyingStyle;

    /// <summary>Tracks whether this control uses any potential named skin-part brush resources.</summary>
    private bool _hasSkinPartBrushes;

    /// <summary>Indicates that the arranged bounds must be recalculated.</summary>
    private bool _arrangeDirty = true;

    /// <summary>Indicates that font resolution and derived text-metric updates have completed.</summary>
    private bool _fontReady;

    /// <summary>Stores selection state assigned by the items host.</summary>
    private bool _isItemSelected;

    /// <summary>Stores the pointer-over state, including descendants.</summary>
    private bool _isPointerOver;

    /// <summary>Stores the constraint flag from the last arrangement pass.</summary>
    private bool _lastConstrain;

    /// <summary>Indicates that the desired size must be recalculated.</summary>
    private bool _measureDirty = true;

    /// <summary>Indicates that the control needs preparation before layout.</summary>
    private bool _preparePending = true;

    /// <summary>Stores the converter registry revision used by the last style application.</summary>
    private int _appliedConverters = -1;

    /// <summary>Stores the brush registry revision used by the applied style.</summary>
    private long _appliedBrushRevision = -1;

    /// <summary>Stores the style registry revision last applied to this control.</summary>
    private int _appliedRevision = -1;

    /// <summary>Tracks successful font resolution changes for measurement caching.</summary>
    private int _fontResolutionRevision;

    /// <summary>Stores the font resolution revision used by the cached measurement.</summary>
    private int _measureFontRevision = -1;

    /// <summary>Stores the font registry revision used for the last resolution.</summary>
    private int _resolvedRegistryRevision = -1;

    /// <summary>Stores the data item explicitly assigned to this control.</summary>
    private object? _dataContext;

    /// <summary>Stores the explicitly selected style identifier.</summary>
    private string _styleId = string.Empty;

    /// <summary>Stores the workspace epoch in which arrangement was last invalidated.</summary>
    private ulong _arrangeInvalidationEpoch;

    /// <summary>Stores the workspace epoch in which measurement was last invalidated.</summary>
    private ulong _measureInvalidationEpoch;

    /// <summary>Stores the workspace inheritance revision checked by the last font resolution.</summary>
    private ulong _resolvedFontInheritanceRevision;

    /// <summary>Stores the workspace epoch in which visual state was last invalidated.</summary>
    private ulong _visualInvalidationEpoch;

    /// <summary>Tracks visual invalidation without consuming state while drawing.</summary>
    private ulong _visualRevision;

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
    public Brush Background
    {
        get => ConfigBackground;
        set => ConfigBackground = value;
    }

    /// <summary>
    /// Gets the effective Border value or sets a local override.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Brush Border
    {
        get => ConfigBorder;
        set => ConfigBorder = value;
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
            {
                OnDetached();
                DisconnectVisualBrushes();
            }
            _workspace = value;
            _measureInvalidationEpoch = 0;
            _arrangeInvalidationEpoch = 0;
            _visualInvalidationEpoch = 0;
            _appliedRevision = -1;
            if (_workspace is not null)
            {
                OnAttached();
                RefreshVisualBrushes();
            }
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
    internal Brush ConfigBackground
    {
        get => _styleBackground.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_styleBackground.SetLocal(value))
                NotifyBrushChanged(BackgroundChangedArgs);
        }
    }

    /// <summary>
    /// Gets or locally overrides the styled border brush value.
    /// </summary>
    internal Brush ConfigBorder
    {
        get => _styleBorder.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_styleBorder.SetLocal(value))
                NotifyBrushChanged(BorderChangedArgs);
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
    /// Gets or locally overrides the styled foreground value.
    /// </summary>
    internal Brush ConfigForeground
    {
        get => _styleForeground.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_styleForeground.SetLocal(value))
                NotifyBrushChanged(ForegroundChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets Foreground; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Brush Foreground
    {
        get => ConfigForeground;
        set => ConfigForeground = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled hover background value.
    /// </summary>
    internal Brush ConfigHoverBackground
    {
        get => _styleHoverBackground.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_styleHoverBackground.SetLocal(value))
                NotifyBrushChanged(HoverBackgroundChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets HoverBackground; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Brush HoverBackground
    {
        get => ConfigHoverBackground;
        set => ConfigHoverBackground = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled pressed background value.
    /// </summary>
    internal Brush ConfigPressedBackground
    {
        get => _stylePressedBackground.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_stylePressedBackground.SetLocal(value))
                NotifyBrushChanged(PressedBackgroundChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets PressedBackground; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Brush PressedBackground
    {
        get => ConfigPressedBackground;
        set => ConfigPressedBackground = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled disabled background value.
    /// </summary>
    internal Brush ConfigDisabledBackground
    {
        get => _styleDisabledBackground.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_styleDisabledBackground.SetLocal(value))
                NotifyBrushChanged(DisabledBackgroundChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets DisabledBackground; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Brush DisabledBackground
    {
        get => ConfigDisabledBackground;
        set => ConfigDisabledBackground = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled focused border value.
    /// </summary>
    internal Brush ConfigFocusedBorder
    {
        get => _styleFocusedBorder.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_styleFocusedBorder.SetLocal(value))
                NotifyBrushChanged(FocusedBorderChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets FocusedBorder; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Brush FocusedBorder
    {
        get => ConfigFocusedBorder;
        set => ConfigFocusedBorder = value;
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
    /// Gets or locally overrides the styled disabled foreground value.
    /// </summary>
    internal Brush ConfigDisabledForeground
    {
        get => _styleDisabledForeground.Value;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (_styleDisabledForeground.SetLocal(value))
                NotifyBrushChanged(DisabledForegroundChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets DisabledForeground; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Typography")]
    public Brush DisabledForeground
    {
        get => ConfigDisabledForeground;
        set => ConfigDisabledForeground = value;
    }

    /// <summary>
    /// Gets or locally overrides the styled tooltip value.
    /// </summary>
    internal string ConfigToolTip
    {
        get => _styleToolTip.Value;
        set
        {
            if (_styleToolTip.SetLocal(value ?? string.Empty))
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

    /// <summary>
    /// Ensures that the current style registry values are applied to this control.
    /// </summary>
    internal void EnsureStyle()
    {
        var registry = Workspace?.Registry ?? FactoryRegistry ?? DetachedRegistry;
        if (_applyingStyle ||
            (ReferenceEquals(_appliedRegistry, registry.Styles) &&
             _appliedRevision == registry.Styles.Revision &&
             _appliedConverters == registry.Converters.Revision &&
             _appliedBrushRevision == registry.Brushes.Revision))
            return;
        bool hadSkinPartBrushes = _hasSkinPartBrushes;
        _applyingStyle = true;
        try
        {
            string? defaultStyle = DefaultStyleName;

            if (defaultStyle is not null)
                registry.Styles.Validate(defaultStyle);

            if (StyleId.Length > 0)
                registry.Styles.Validate(StyleId);

            ResetStyledValues();

            if (defaultStyle is not null)
                registry.Styles.ApplyChain(this, defaultStyle);

            if (StyleId.Length > 0 && StyleId != defaultStyle)
                registry.Styles.ApplyChain(this, StyleId);
            CommitStyledValues();
            RefreshVisualBrushes();
            _appliedRegistry = registry.Styles;
            _appliedRevision = registry.Styles.Revision;
            _appliedConverters = registry.Converters.Revision;
            _appliedBrushRevision = registry.Brushes.Revision;
            if (hadSkinPartBrushes || _hasSkinPartBrushes)
                InvalidateVisual();
        }
        finally
        {
            _applyingStyle = false;
        }
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(System.ComponentModel.PropertyChangedEventArgs notification)
    {
        if (notification.PropertyName == nameof(DataContext))
            return;
        if (notification.PropertyName is nameof(Font) or nameof(FontName) or nameof(FontSize) or nameof(FontWeight) or nameof(FontStyle) or nameof(FontRenderingMode))
        {
            Workspace?.InvalidateFontInheritance();
            InvalidateLayoutCore(measure: true, prepareAll: true);
            return;
        }

        if (notification.PropertyName == nameof(StyleId))
            _appliedRevision = -1;
        if (notification.PropertyName == nameof(ZIndex))
        {
            Parent?.InvalidateOrder();
            InvalidateVisual();
            return;
        }

        if (notification.PropertyName is nameof(HorizontalAlignment) or nameof(VerticalAlignment)
            or nameof(ContentControl.ContentHorizontalAlignment) or nameof(ContentControl.ContentVerticalAlignment)
            or nameof(TextBlock.TextHorizontalAlignment) or nameof(TextBlock.TextVerticalAlignment))
        {
            InvalidateArrange();
            return;
        }

        if (notification.PropertyName is
            nameof(Opacity) or
            nameof(Background) or
            nameof(Border) or
            nameof(Foreground) or
            nameof(HoverBackground) or
            nameof(PressedBackground) or
            nameof(DisabledBackground) or
            nameof(DisabledForeground) or
            nameof(ShowFocusVisual) or
            nameof(FocusedBorder) or
            nameof(IsEnabled) or nameof(IsFocusable) or nameof(IsHitTestVisible) or nameof(TabIndex) or
            nameof(IsItemSelected) or
            "IsPressed" or "IsReleased" or "IsHeld" or
            nameof(IsFocused) or nameof(IsHovered) or nameof(IsPointerOver))
        {
            InvalidateVisual();
            return;
        }
        InvalidateMeasure();
    }

    /// <summary>
    /// Prepares styles and font resources before layout.
    /// </summary>
    internal virtual void Prepare()
    {
        EnsureStyle();
        // Derived preparation must never reuse metrics from a retired workspace font cache.
        if (Workspace?.LayoutFont is IFont fallback)
        {
            try
            {
                EnsureFont(fallback);
            }
            catch
            {
                InvalidateMeasure();
                throw;
            }
        }
    }

    /// <summary>
    /// Checks whether the current control tree permits mutation.
    /// </summary>
    internal void VerifyTreeMutation()
    {
        for (Control? node = this; node is not null; node = node.Parent)
            if ((node.Workspace ?? node.RootOwner) is Workspace root)
            {
                root.VerifyTreeMutation();
                return;
            }
    }

    /// <summary>
    /// Invalidates layout after a change in an external, non-observable resource.
    /// </summary>
    public virtual void InvalidateLayout() => InvalidateMeasure();

    /// <summary>
    /// Connects resources when this control joins a workspace.
    /// </summary>
    protected virtual void OnAttached()
    {
    }

    /// <summary>
    /// Disconnects resources when this control leaves its root.
    /// </summary>
    protected virtual void OnDetached()
    {
    }

    /// <summary>Collects the effective brushes used by this control's visual presentation.</summary>
    /// <param name="brushes">The reference-identity set receiving non-null brushes.</param>
    /// <remarks>Derived controls must include the base implementation and collect only their effective,
    /// borrowed brush instances. The collection is refreshed on attachment and brush replacement, not during drawing.</remarks>
    protected virtual void CollectVisualBrushes(HashSet<Brush> brushes)
    {
        brushes.Add(Background);
        brushes.Add(Border);
        brushes.Add(DisabledBackground);
        brushes.Add(DisabledForeground);
        brushes.Add(FocusedBorder);
        brushes.Add(Foreground);
        brushes.Add(HoverBackground);
        brushes.Add(PressedBackground);

        if ((_appliedRevision >= 0 || _applyingStyle) && Workspace?.Registry is { Skin: { } skin } registry)
            _hasSkinPartBrushes |= skin.CollectPartBrushes(this, registry, brushes);
    }

    /// <summary>Determines whether an inherited skin part is drawn through the control's own style chain.</summary>
    /// <param name="part">The skin part identifier.</param>
    /// <returns>Whether the inherited part participates in brush observation.</returns>
    internal virtual bool UsesControlSkinPart(string part) => true;

    /// <summary>Collects the brushes referenced by an explicitly drawn shared skin style part.</summary>
    /// <param name="style">The shared skin style identifier.</param>
    /// <param name="brushes">The reference-identity set receiving available brushes.</param>
    /// <param name="part">The optional part name. Null includes all parts of the style.</param>
    /// <remarks>Use this in CollectVisualBrushes for parts drawn through ControlDrawContext.DrawSkinStylePart.</remarks>
    protected void CollectSkinStyleBrushes(string style, HashSet<Brush> brushes, string? part = null)
    {
        if ((_appliedRevision >= 0 || _applyingStyle) && Workspace?.Registry is { Skin: { } skin } registry)
            _hasSkinPartBrushes |= skin.CollectStylePartBrushes(style, part, registry, brushes);
    }

    /// <summary>Refreshes brush subscriptions before notifying observers of an effective brush replacement.</summary>
    /// <param name="notification">The cached notification for the replaced brush property.</param>
    protected void NotifyBrushChanged(PropertyChangedEventArgs notification)
    {
        RefreshVisualBrushes();
        NotifyPropertyChanged(notification);
    }

    /// <summary>Reconciles effective brush subscriptions when a brush property or collection changes.</summary>
    /// <remarks>Detached controls borrow brushes without retaining event subscriptions. Derived controls
    /// should call this method after changing additional brushes used by their presentation.</remarks>
    protected void RefreshVisualBrushes()
    {
        if (Workspace is null)
            return;

        var observed = _observedVisualBrushes ??= new HashSet<Brush>(ReferenceEqualityComparer.Instance);
        var pending = _pendingVisualBrushes ??= new HashSet<Brush>(ReferenceEqualityComparer.Instance);
        var handler = _visualBrushChangedHandler ??= OnVisualBrushChanged;

        pending.Clear();
        _hasSkinPartBrushes = false;
        CollectVisualBrushes(pending);

        foreach (Brush brush in observed)
            if (!pending.Contains(brush))
                brush.PropertyChanged -= handler;

        foreach (Brush brush in pending)
            if (!observed.Contains(brush))
                brush.PropertyChanged += handler;

        _observedVisualBrushes = pending;
        _pendingVisualBrushes = observed;
        observed.Clear();
    }

    /// <summary>Removes all brush subscriptions when leaving the workspace.</summary>
    private void DisconnectVisualBrushes()
    {
        if (_observedVisualBrushes is not { } observed || _visualBrushChangedHandler is not { } handler)
            return;

        foreach (Brush brush in observed)
            brush.PropertyChanged -= handler;

        observed.Clear();
        _pendingVisualBrushes?.Clear();
        _hasSkinPartBrushes = false;
    }

    /// <summary>Invalidates the presentation when a borrowed effective brush is mutated.</summary>
    /// <param name="sender">The brush reporting a change.</param>
    /// <param name="notification">The changed brush property.</param>
    private void OnVisualBrushChanged(object? sender, PropertyChangedEventArgs notification)
    {
        if (Workspace is not null && sender is Brush brush && _observedVisualBrushes?.Contains(brush) == true)
            InvalidateVisual();
    }

    /// <summary>
    /// Raises a property change notification for the focus state.
    /// </summary>
    internal void NotifyFocus() => NotifyPropertyChanged(FocusedArgs);

    /// <summary>
    /// Invalidates measurement for this control and its layout ancestors.
    /// </summary>
    protected internal void InvalidateMeasure() => InvalidateLayoutCore(true);

    /// <summary>Marks this control and its ancestors as visually changed without invalidating layout.</summary>
    /// <remarks>
    /// The current renderer continues drawing each frame. This records a revision for renderer caches;
    /// it does not create a bitmap cache or immediately draw. Call on the workspace thread outside Draw.
    /// </remarks>
    public void InvalidateVisual()
    {
        ulong epoch = Workspace?.VisualInvalidationEpoch ?? 0;
        for (Control? control = this; control is not null; control = control.Parent)
        {
#if LAYOUT_METRICS
            LayoutMetrics.Visit(control);
#endif
            if (epoch != 0 && control._visualInvalidationEpoch == epoch)
                break;

            control._visualInvalidationEpoch = epoch;
            control._visualRevision = unchecked(control._visualRevision + 1);
        }
    }

    /// <summary>Invalidates arrangement for this control and its ancestors while preserving measured sizes.</summary>
    /// <remarks>Schedules a layout pass for the next update and marks affected visuals as changed.</remarks>
    public void InvalidateArrange() => InvalidateLayoutCore(false);

    /// <summary>Schedules preparation along the changed branch while preserving its measured size.</summary>
    internal void InvalidatePreparation()
    {
        for (Control? control = this; control is not null; control = control.Parent)
        {
#if LAYOUT_METRICS
            LayoutMetrics.Visit(control);
#endif
            control._preparePending = true;
        }

        Workspace?.ScheduleControlLayout(measure: false, prepare: true);
    }

    /// <summary>Consumes pending preparation before invoking code that may schedule it again.</summary>
    /// <param name="dirtyOnly">Whether to skip branches without pending preparation.</param>
    /// <returns>Whether preparation should run for this control.</returns>
    internal bool BeginPreparation(bool dirtyOnly)
    {
        if (dirtyOnly && !_preparePending)
            return false;

        _preparePending = false;
        return true;
    }

    /// <summary>Marks the affected ancestor chain and schedules the workspace once.</summary>
    /// <param name="measure">Whether to invalidate measurement as well as arrangement.</param>
    /// <param name="prepareAll">Whether inherited font changes may also affect overlay trees.</param>
    private void InvalidateLayoutCore(bool measure, bool prepareAll = false)
    {
        Workspace? workspace = Workspace;
        Control? localRoot = workspace?.LocalLayoutRoot;
        if (localRoot is not null)
        {
            Control? ancestor = this;
            while (ancestor is not null && !ReferenceEquals(ancestor, localRoot))
                ancestor = ancestor.Parent;
            localRoot = ancestor;
        }

        if (prepareAll && localRoot is null)
            workspace?.InvalidateLayout();

        ulong layoutEpoch = localRoot is null ? workspace?.LayoutInvalidationEpoch ?? 0 : 0;
        ulong visualEpoch = workspace?.VisualInvalidationEpoch ?? 0;
        for (Control? control = this; control is not null; control = control.Parent)
        {
#if LAYOUT_METRICS
            LayoutMetrics.Visit(control);
#endif
            if (layoutEpoch != 0 &&
                (measure ? control._measureInvalidationEpoch : control._arrangeInvalidationEpoch) == layoutEpoch)
            {
                if (control._visualInvalidationEpoch != visualEpoch)
                    control.InvalidateVisual();
                return;
            }

            if (measure)
            {
                control._measureDirty = true;
                control._preparePending = true;
                control._measureInvalidationEpoch = layoutEpoch;
            }

            control._arrangeDirty = true;
            control._arrangeInvalidationEpoch = layoutEpoch;
            if (visualEpoch == 0 || control._visualInvalidationEpoch != visualEpoch)
            {
                control._visualInvalidationEpoch = visualEpoch;
                control._visualRevision = unchecked(control._visualRevision + 1);
            }

            if (ReferenceEquals(control, localRoot))
            {
                control.Parent?.InvalidateVisual();
                return;
            }

            // An attached ancestor can own an invalidated child before attachment is committed.
            workspace ??= control.Workspace;
        }

        workspace?.ScheduleControlLayout(measure, prepare: measure);
    }

    /// <summary>
    /// Measures the control within the available layout size.
    /// </summary>
    /// <param name="context">The context for this operation.</param>
    /// <param name="available">The available size for measurement.</param>
    internal void Measure(ControlLayoutContext context, Size2 available)
    {
#if LAYOUT_METRICS
        LayoutMetrics.MeasureCalls++;
#endif
        try
        {
            EnsureFont(context.DefaultFont);
        }
        catch
        {
            InvalidateMeasure();
            throw;
        }

        if (!_measureDirty && _measureFontRevision == _fontResolutionRevision && _lastAvailable.Width == available.Width && _lastAvailable.Height == available.Height && ReferenceEquals(_measureFont, context.DefaultFont))
            return;
        Workspace?.ObserveExternalLayout();
        _measureDirty = false;
#if LAYOUT_METRICS
        LayoutMetrics.Measures++;
#endif
        _measureFontRevision = _fontResolutionRevision;
        _arrangeDirty = true;
        _lastAvailable = available;
        _measureFont = context.DefaultFont;
        try
        {
            Validate();
            if (!IsVisible)
            {
                DesiredSize = Size2.Zero;
                return;
            }

            Insets2 margin = Margin, padding = Padding;
            float width = MathF.Max(0, available.Width - margin.Horizontal);
            float height = MathF.Max(0, available.Height - margin.Vertical);
            float? layoutWidth = LayoutWidth, layoutHeight = LayoutHeight;
            Size2 content = MeasureOverride(context, new Size2(MathF.Max(0, (layoutWidth ?? width) - padding.Horizontal), MathF.Max(0, (layoutHeight ?? height) - padding.Vertical)));
            ValidateSize(content, false);
            DesiredSize = new Size2(MathF.Max(MinWidth, layoutWidth ?? content.Width + padding.Horizontal) + margin.Horizontal, MathF.Max(MinHeight, layoutHeight ?? content.Height + padding.Vertical) + margin.Vertical);
            ValidateSize(DesiredSize, false);
        }
        catch
        {
            InvalidateMeasure();
            throw;
        }
    }

    /// <summary>
    /// Arranges the control within the specified layout bounds.
    /// </summary>
    /// <param name="slot">The layout bounds assigned to the control.</param>
    /// <param name="constrain">Whether to constrain the arranged size to the available bounds.</param>
    internal void Arrange(Bounds2 slot, bool constrain = false)
    {
#if LAYOUT_METRICS
        LayoutMetrics.ArrangeCalls++;
#endif
        if (!_arrangeDirty && _lastSlot.X == slot.X && _lastSlot.Y == slot.Y && _lastSlot.Width == slot.Width && _lastSlot.Height == slot.Height && _lastConstrain == constrain)
            return;
        Workspace?.ObserveExternalLayout();
        _arrangeDirty = false;
#if LAYOUT_METRICS
        LayoutMetrics.Arranges++;
#endif
        _lastSlot = slot;
        _lastConstrain = constrain;
        try
        {
            if (!IsVisible)
            {
                if (Bounds != Bounds2.Zero)
                {
                    Bounds = Bounds2.Zero;
                    InvalidateVisual();
                }
                return;
            }

            if (!IsAlignment(HorizontalAlignment) || !IsAlignment(VerticalAlignment))
                throw new InvalidOperationException("Invalid control alignment.");

            Insets2 m = Margin;
            float availableWidth = MathF.Max(0, slot.Width - m.Horizontal);
            float availableHeight = MathF.Max(0, slot.Height - m.Vertical);
            float width = LayoutWidth ?? (HorizontalAlignment == LayoutAlignment.Stretch ? availableWidth : MathF.Max(0, DesiredSize.Width - m.Horizontal));
            float height = LayoutHeight ?? (VerticalAlignment == LayoutAlignment.Stretch ? availableHeight : MathF.Max(0, DesiredSize.Height - m.Vertical));
            width = MathF.Max(MinWidth, width);
            height = MathF.Max(MinHeight, height);
            if (constrain)
            {
                width = MathF.Min(width, availableWidth);
                height = MathF.Min(height, availableHeight);
            }

            Bounds2 nextBounds = new(slot.X + m.Left + Align(availableWidth - width, HorizontalAlignment), slot.Y + m.Top + Align(availableHeight - height, VerticalAlignment), width, height);
            if (Bounds != nextBounds)
            {
                Bounds = nextBounds;
                InvalidateVisual();
            }
            ArrangeOverride(ContentBounds);
        }
        catch
        {
            InvalidateArrange();
            throw;
        }
    }

    /// <summary>
    /// Gets the clipping bounds for a child control.
    /// </summary>
    /// <param name="child">The child control.</param>
    /// <returns>The result of the operation.</returns>
    internal virtual Bounds2 GetChildClip(Control child) => ContentBounds;

    /// <summary>
    /// Determines whether the specified point lies inside the bounds.
    /// </summary>
    /// <param name="bounds">The bounds to test.</param>
    /// <param name="x">The horizontal coordinate.</param>
    /// <param name="y">The vertical coordinate.</param>
    /// <returns>The result of the operation.</returns>
    internal static bool Contains(Bounds2 bounds, float x, float y) => x >= bounds.Left && x < bounds.Right && y >= bounds.Top && y < bounds.Bottom;

    /// <summary>
    /// Calculates the intersection of two rectangles.
    /// </summary>
    /// <param name="a">The first value.</param>
    /// <param name="b">The second value.</param>
    /// <returns>The result of the operation.</returns>
    internal static Bounds2 Intersect(Bounds2 a, Bounds2 b)
    {
        float x = MathF.Max(a.Left, b.Left), y = MathF.Max(a.Top, b.Top);
        return new Bounds2(x, y, MathF.Max(0, MathF.Min(a.Right, b.Right) - x), MathF.Max(0, MathF.Min(a.Bottom, b.Bottom) - y));
    }

    /// <summary>
    /// Determines whether this control and its ancestors are available for interaction.
    /// </summary>
    /// <param name="hitTest">Whether hit-test visibility must also be checked.</param>
    /// <returns>The result of the operation.</returns>
    internal bool IsAvailable(bool hitTest = false)
    {
        for (Control? node = this; node is not null; node = node.Parent)
            if (!node.IsVisible || !node.IsEnabled || (hitTest && !node.IsHitTestVisible))
                return false;
        return Workspace is not null;
    }

    /// <summary>
    /// Dispatches an input event to the control.
    /// </summary>
    /// <param name="context">The context for this operation.</param>
    /// <param name="args">The input event arguments.</param>
    internal void Input(ControlInputContext context, ControlInputEventArgs args)
    {
        OnInput(context, args);
        if (args.Handled)
            InvalidateVisual();
    }

    /// <summary>Dispatches the ancestor-to-target preview phase of routed input.</summary>
    /// <param name="context">The input context used for pointer capture and focus.</param>
    /// <param name="args">The borrowed routing state for the current event.</param>
    internal void PreviewInput(ControlInputContext context, ControlInputEventArgs args)
    {
        OnPreviewInput(context, args);
        if (args.Handled)
            InvalidateVisual();
    }

    /// <summary>
    /// Updates the control using the elapsed frame time.
    /// </summary>
    /// <param name="elapsed">The elapsed time since the previous update.</param>
    internal void Update(TimeSpan elapsed) => OnUpdate(elapsed);

    /// <summary>
    /// Cancels the current interaction state.
    /// </summary>
    internal void CancelInteraction() => OnInteractionCancelled();

    /// <summary>
    /// Notifies the control that keyboard focus was lost.
    /// </summary>
    internal void LoseFocus() => OnFocusLost();

    /// <summary>
    /// Cancels keyboard interaction when focus leaves; pointer-specific controls may retain capture.
    /// </summary>
    protected virtual void OnFocusLost() => OnInteractionCancelled();

    /// <summary>
    /// Notifies the control that pointer capture was lost.
    /// </summary>
    /// <param name="pointer">The pointer whose capture was lost.</param>
    internal void PointerCaptureLost(ControlPointer pointer) => OnPointerCaptureLost(pointer);

    /// <summary>
    /// Called after this control loses capture for one pointer.
    /// </summary>
    /// <param name="pointer">The pointer that is no longer captured by this control.</param>
    protected virtual void OnPointerCaptureLost(ControlPointer pointer) => OnInteractionCancelled();

    /// <summary>
    /// Draws the control.
    /// </summary>
    /// <param name="context">The context for this operation.</param>
    internal void Paint(ControlDrawContext context)
    {
        OnDraw(context);
    }

    /// <summary>
    /// Draws the border and focus overlay.
    /// </summary>
    /// <param name="context">The context for this operation.</param>
    internal void PaintOverlay(ControlDrawContext context)
    {
        if (!DrawsDecoration)
            return;

        context.StrokeRectangle(LocalBounds, Border, BorderThickness);
        if (IsFocused && ShowFocusVisual && (!UseSkinFocus || !context.DrawSkinPart(this, "Focus", LocalBounds, FocusVisualState)))
            context.StrokeRectangle(LocalBounds, ConfigFocusedBorder, 1);
    }

    /// <summary>
    /// Measures content inside the control's padding.
    /// </summary>
    /// <param name="context">The layout context used to resolve fonts and measure content.</param>
    /// <param name="available">The available space inside the control padding.</param>
    /// <returns>The desired content size, excluding padding and margin.</returns>
    protected virtual Size2 MeasureOverride(ControlLayoutContext context, Size2 available) => Size2.Zero;

    /// <summary>
    /// Arranges children inside absolute logical content bounds.
    /// </summary>
    /// <param name="contentBounds">The absolute logical bounds inside the control padding.</param>
    protected virtual void ArrangeOverride(Bounds2 contentBounds)
    {
    }

    /// <summary>
    /// Receives a routed input event; set Handled to stop bubbling.
    /// </summary>
    /// <param name="context">The input context used for focus and pointer capture.</param>
    /// <param name="args">The routed input event and its handled state.</param>
    protected virtual void OnInput(ControlInputContext context, ControlInputEventArgs args)
    {
    }

    /// <summary>Observes routed input from ancestors to the target before normal bubbling.</summary>
    /// <param name="context">The input context used to manage focus and pointer capture.</param>
    /// <param name="args">The borrowed event state. Setting Handled prevents further preview and bubbling.</param>
    /// <remarks>Gesture containers can defer capture until a movement threshold is reached, preserving child clicks.</remarks>
    protected virtual void OnPreviewInput(ControlInputContext context, ControlInputEventArgs args)
    {
    }

    /// <summary>
    /// Updates runtime state using only the supplied elapsed time.
    /// </summary>
    /// <param name="elapsed">The elapsed time since the previous update.</param>
    protected virtual void OnUpdate(TimeSpan elapsed)
    {
    }

    /// <summary>
    /// Clears transient interaction when capture or focus becomes invalid.
    /// </summary>
    protected virtual void OnInteractionCancelled()
    {
    }

    /// <summary>
    /// Draws in local coordinates. The root owns batch and clipping scopes.
    /// </summary>
    /// <param name="context">The drawing context for the current control.</param>
    protected virtual void OnDraw(ControlDrawContext context)
    {
        if (DrawsDecoration && !context.DrawSkinPart(this, "Background", LocalBounds))
            context.FillRectangle(LocalBounds, Background);
    }

    /// <summary>
    /// Calculates the offset for the requested alignment.
    /// </summary>
    /// <param name="spare">The unoccupied layout space.</param>
    /// <param name="alignment">The alignment to apply.</param>
    /// <returns>The result of the operation.</returns>
    private static float Align(float spare, LayoutAlignment alignment) => alignment switch
    {
        LayoutAlignment.Center => spare / 2,
        LayoutAlignment.End => spare,
        _ => 0
    };

    /// <summary>
    /// Validates a layout size.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <param name="allowInfinity">Whether infinite dimensions are permitted.</param>
    internal static void ValidateSize(Size2 value, bool allowInfinity)
    {
        if (float.IsNaN(value.Width) || float.IsNaN(value.Height) || value.Width < 0 || value.Height < 0 || (!allowInfinity && (!float.IsFinite(value.Width) || !float.IsFinite(value.Height))))
            throw new ArgumentOutOfRangeException(nameof(value), "Layout sizes must be nonnegative and finite.");
    }

    /// <summary>
    /// Validates layout and appearance properties.
    /// </summary>
    private void Validate()
    {
        if (!float.IsFinite(MinWidth) || !float.IsFinite(MinHeight) || MinWidth < 0 || MinHeight < 0)
            throw new InvalidOperationException("Invalid minimum size.");
        if (Width is float w && (!float.IsFinite(w) || w < 0))
            throw new InvalidOperationException("Invalid control width.");
        if (Height is float h && (!float.IsFinite(h) || h < 0))
            throw new InvalidOperationException("Invalid control height.");
        if (!float.IsFinite(Opacity) || Opacity < 0 || Opacity > 1)
            throw new InvalidOperationException("Opacity must be in [0, 1].");
        if (!float.IsFinite(BorderThickness) || BorderThickness < 0)
            throw new InvalidOperationException("Invalid border thickness.");
        ValidateInsets(Margin);
        ValidateInsets(Padding);
        if (!IsAlignment(HorizontalAlignment) || !IsAlignment(VerticalAlignment))
            throw new InvalidOperationException("Invalid control alignment.");
    }

    /// <summary>
    /// Determines whether an alignment value is supported.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    /// <returns>The result of the operation.</returns>
    internal static bool IsAlignment(LayoutAlignment value) => value is LayoutAlignment.Start or LayoutAlignment.Center or LayoutAlignment.End or LayoutAlignment.Stretch;

    /// <summary>
    /// Validates that inset values are finite and nonnegative.
    /// </summary>
    /// <param name="value">The value to validate.</param>
    private static void ValidateInsets(Insets2 value)
    {
        if (!float.IsFinite(value.Left) || !float.IsFinite(value.Top) || !float.IsFinite(value.Right) || !float.IsFinite(value.Bottom) || value.Left < 0 || value.Top < 0 || value.Right < 0 || value.Bottom < 0)
            throw new InvalidOperationException("Insets must be finite and nonnegative.");
    }

    /// <summary>
    /// Gets the matching font for measuring text, resolving it only when its request changes.
    /// </summary>
    /// <param name="context">The layout or drawing context supplying the fallback font.</param>
    /// <returns>The resolved font used for the current operation.</returns>
    protected internal IFont GetFont(ControlLayoutContext context)
    {
        EnsureFont(context.DefaultFont);
        return _resolvedFont!;
    }

    /// <summary>
    /// Gets the last measured font for drawing without performing registry or cache lookups.
    /// </summary>
    /// <param name="context">The layout or drawing context supplying the fallback font.</param>
    /// <returns>The resolved font used for the current operation.</returns>
    protected internal IFont GetFont(ControlDrawContext context) => _resolvedFont ?? Font ?? context.DefaultFont;

    /// <summary>
    /// Invalidates derived text metrics when the resolved font request or font resources change.
    /// </summary>
    protected virtual void OnFontChanged()
    {
    }

    /// <summary>
    /// Resolves the effective font when the font request changes.
    /// </summary>
    /// <param name="fallback">The fallback font.</param>
    private void EnsureFont(IFont fallback)
    {
        Workspace? workspace = Workspace;
        int revision = workspace?.FontRevision ?? 0;
        ulong inheritanceRevision = workspace?.FontInheritanceRevision ?? 0;
        bool current = _fontReady && ReferenceEquals(_resolvedFallback, fallback) &&
            ReferenceEquals(_resolvedFontWorkspace, workspace) && _resolvedRegistryRevision == revision;
        if (workspace is not null && current && _resolvedFontInheritanceRevision == inheritanceRevision)
            return;

        IFont? configuredFont = Font;
        ControlFontRequest inherited = default;
        Control? parent = Parent ?? workspace?.FontParent(this);

        if (parent is not null)
        {
            parent.EnsureFont(fallback);

            if (configuredFont is null)
                inherited = parent._fontRequest;
        }

        FontRenderingMode mode = _styleFontRenderingMode.Value ?? parent?._fontRequest.RenderingMode ??
            workspace?.EffectiveFontRenderingMode ?? fallback.RenderingMode;
        var request = configuredFont is not null && _styleFont.HasLocalValue
            ? new ControlFontRequest(null, null, null, null, configuredFont, mode)
            : new ControlFontRequest(_styleFontName.Value ?? inherited.Name, _styleFontSize.Value ?? inherited.Size,
                _styleFontWeight.Value ?? inherited.Weight, _styleFontStyle.Value ?? inherited.Style, configuredFont ?? inherited.Source, mode);
        if (current && _fontRequest == request)
        {
            _resolvedFontInheritanceRevision = inheritanceRevision;
            return;
        }
        IFont font;
        if (!request.HasDescriptor)
            font = (request.Source ?? fallback).WithRenderingMode(mode);
        else if (workspace is not null)
            font = workspace.ResolveFont(request, fallback);
        else
            throw new InvalidOperationException("Attach a control to a Workspace before resolving named font properties.");
        // Commit only after successful resolution, so failed requests never become reusable cache entries.
        _resolvedFont = font;
        _fontRequest = request;
        _resolvedFallback = fallback;
        _resolvedFontWorkspace = workspace;
        _resolvedRegistryRevision = revision;
        _resolvedFontInheritanceRevision = inheritanceRevision;
        _fontReady = false;
        unchecked
        {
            _fontResolutionRevision++;
        }

        OnFontChanged();
        _fontReady = true;
    }

    /// <summary>
    /// Commits a candidate tooltip content value.
    /// </summary>
    /// <param name="candidate">The candidate style property.</param>
    /// <param name="changed">Whether the effective value changed.</param>
    private void CommitToolTipContent(StyleProperty<Control?> candidate, bool changed)
    {
        if (changed)
        {
            VerifyTreeMutation();
            for (Control? ancestor = this; ancestor is not null; ancestor = ancestor.Parent)
                if (ReferenceEquals(ancestor, candidate.Value))
                    throw new InvalidOperationException("Tooltip content cannot contain its owner or an ancestor.");
            if (candidate.Value is not null || _toolTipPresenter is not null)
                ToolTipPresenter.Content = candidate.Value;
        }

        _styleToolTipContent = candidate;
        if (changed)
            NotifyPropertyChanged(ToolTipContentChangedArgs);
    }

    /// <summary>
    /// Applies this control's explicit style values without replacing local assignments.
    /// </summary>
    /// <param name="style">The explicit style values to apply.</param>
    public virtual void ApplyStyle(Style style)
    {
        ArgumentNullException.ThrowIfNull(style);
        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(IsVisible):
                    if (_styleIsVisible.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(IsVisibleChangedArgs);
                    break;
                case nameof(IsEnabled):
                    if (_styleIsEnabled.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(IsEnabledChangedArgs);
                    break;
                case nameof(IsHitTestVisible):
                    if (_styleIsHitTestVisible.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(IsHitTestVisibleChangedArgs);
                    break;
                case nameof(IsFocusable):
                    if (_styleIsFocusable.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(IsFocusableChangedArgs);
                    break;
                case nameof(ZIndex):
                    if (_styleZIndex.Apply(Converters.Convert<int>("Int32", entry.Value)))
                        NotifyPropertyChanged(ZIndexChangedArgs);
                    break;
                case nameof(TabIndex):
                    if (_styleTabIndex.Apply(Converters.Convert<int>("Int32", entry.Value)))
                        NotifyPropertyChanged(TabIndexChangedArgs);
                    break;
                case nameof(Width):
                    if (_styleWidth.Apply(Converters.Convert<float?>("NullableSingle", entry.Value)))
                        NotifyPropertyChanged(WidthChangedArgs);
                    break;
                case nameof(Height):
                    if (_styleHeight.Apply(Converters.Convert<float?>("NullableSingle", entry.Value)))
                        NotifyPropertyChanged(HeightChangedArgs);
                    break;
                case nameof(Margin):
                    if (_styleMargin.Apply(Converters.Convert<Insets2>("Insets2", entry.Value)))
                        NotifyPropertyChanged(MarginChangedArgs);
                    break;
                case nameof(Padding):
                    if (_stylePadding.Apply(Converters.Convert<Insets2>("Insets2", entry.Value)))
                        NotifyPropertyChanged(PaddingChangedArgs);
                    break;
                case nameof(HorizontalAlignment):
                    if (_styleHorizontalAlignment.Apply(Converters.Convert<LayoutAlignment>("LayoutAlignment", entry.Value)))
                        NotifyPropertyChanged(HorizontalAlignmentChangedArgs);
                    break;
                case nameof(VerticalAlignment):
                    if (_styleVerticalAlignment.Apply(Converters.Convert<LayoutAlignment>("LayoutAlignment", entry.Value)))
                        NotifyPropertyChanged(VerticalAlignmentChangedArgs);
                    break;
                case nameof(Opacity):
                    if (_styleOpacity.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(OpacityChangedArgs);
                    break;
                case nameof(Background):
                    if (_styleBackground.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(BackgroundChangedArgs);
                    break;
                case nameof(Border):
                    if (_styleBorder.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(BorderChangedArgs);
                    break;
                case nameof(BorderThickness):
                    if (_styleBorderThickness.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(BorderThicknessChangedArgs);
                    break;
                case nameof(FontName):
                    if (_styleFontName.Apply(Converters.Convert<string?>("NullableFontName", entry.Value)))
                        NotifyPropertyChanged(FontNameChangedArgs);
                    break;
                case nameof(FontRenderingMode):
                    if (_styleFontRenderingMode.Apply(Converters.Convert<FontRenderingMode?>("NullableFontRenderingMode", entry.Value)))
                        NotifyPropertyChanged(FontRenderingModeChangedArgs);
                    break;
                case nameof(FontSize):
                    if (_styleFontSize.Apply(Converters.Convert<int?>("NullableFontSize", entry.Value)))
                        NotifyPropertyChanged(FontSizeChangedArgs);
                    break;
                case nameof(FontWeight):
                    if (_styleFontWeight.Apply(Converters.Convert<FontWeight?>("NullableFontWeight", entry.Value)))
                        NotifyPropertyChanged(FontWeightChangedArgs);
                    break;
                case nameof(FontStyle):
                    if (_styleFontStyle.Apply(Converters.Convert<FontStyle?>("NullableFontStyle", entry.Value)))
                        NotifyPropertyChanged(FontStyleChangedArgs);
                    break;
                case nameof(Font):
                    if (_styleFont.Apply(Converters.Convert<IFont?>("Font", entry.Value)))
                        NotifyPropertyChanged(FontChangedArgs);
                    break;
                case nameof(Foreground):
                    if (_styleForeground.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(ForegroundChangedArgs);
                    break;
                case nameof(HoverBackground):
                    if (_styleHoverBackground.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(HoverBackgroundChangedArgs);
                    break;
                case nameof(PressedBackground):
                    if (_stylePressedBackground.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(PressedBackgroundChangedArgs);
                    break;
                case nameof(DisabledBackground):
                    if (_styleDisabledBackground.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(DisabledBackgroundChangedArgs);
                    break;
                case nameof(ShowFocusVisual):
                    if (_styleShowFocusVisual.Apply(Converters.Convert<bool>("Boolean", entry.Value)))
                        NotifyPropertyChanged(ShowFocusVisualChangedArgs);
                    break;
                case nameof(FocusedBorder):
                    if (_styleFocusedBorder.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(FocusedBorderChangedArgs);
                    break;
                case nameof(MinWidth):
                    if (_styleMinWidth.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(MinWidthChangedArgs);
                    break;
                case nameof(MinHeight):
                    if (_styleMinHeight.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(MinHeightChangedArgs);
                    break;
                case nameof(DisabledForeground):
                    if (_styleDisabledForeground.Apply(Converters.Convert<Brush>("Brush", entry.Value)))
                        NotifyBrushChanged(DisabledForegroundChangedArgs);
                    break;
                case nameof(ToolTip):
                    if (_styleToolTip.Apply(Converters.Convert<string>("String", entry.Value) ?? string.Empty))
                        NotifyPropertyChanged(ToolTipChangedArgs);
                    break;
                case nameof(ToolTipContent):
                    {
                        StyleProperty<Control?> candidate = _styleToolTipContent;
                        bool changed = candidate.Apply(Converters.Convert<Control?>("Control", entry.Value));
                        CommitToolTipContent(candidate, changed);
                        break;
                    }

                case nameof(ToolTipDelay):
                    if (_styleToolTipDelay.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ToolTipDelayChangedArgs);
                    break;
                case nameof(ToolTipDuration):
                    if (_styleToolTipDuration.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ToolTipDurationChangedArgs);
                    break;
                case nameof(ToolTipMaxWidth):
                    if (_styleToolTipMaxWidth.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(ToolTipMaxWidthChangedArgs);
                    break;
            }
        }
    }

    /// <summary>
    /// Determines whether a style property has a local override.
    /// </summary>
    /// <param name="property">The name of the style property.</param>
    /// <returns>The result of the operation.</returns>
    internal virtual bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(IsVisible):
                return _styleIsVisible.HasLocalValue;
            case nameof(IsEnabled):
                return _styleIsEnabled.HasLocalValue;
            case nameof(IsHitTestVisible):
                return _styleIsHitTestVisible.HasLocalValue;
            case nameof(IsFocusable):
                return _styleIsFocusable.HasLocalValue;
            case nameof(ZIndex):
                return _styleZIndex.HasLocalValue;
            case nameof(TabIndex):
                return _styleTabIndex.HasLocalValue;
            case nameof(Width):
                return _styleWidth.HasLocalValue;
            case nameof(Height):
                return _styleHeight.HasLocalValue;
            case nameof(Margin):
                return _styleMargin.HasLocalValue;
            case nameof(Padding):
                return _stylePadding.HasLocalValue;
            case nameof(HorizontalAlignment):
                return _styleHorizontalAlignment.HasLocalValue;
            case nameof(VerticalAlignment):
                return _styleVerticalAlignment.HasLocalValue;
            case nameof(Opacity):
                return _styleOpacity.HasLocalValue;
            case nameof(Background):
                return _styleBackground.HasLocalValue;
            case nameof(Border):
                return _styleBorder.HasLocalValue;
            case nameof(BorderThickness):
                return _styleBorderThickness.HasLocalValue;
            case nameof(FontName):
                return _styleFontName.HasLocalValue;
            case nameof(FontRenderingMode):
                return _styleFontRenderingMode.HasLocalValue;
            case nameof(FontSize):
                return _styleFontSize.HasLocalValue;
            case nameof(FontWeight):
                return _styleFontWeight.HasLocalValue;
            case nameof(FontStyle):
                return _styleFontStyle.HasLocalValue;
            case nameof(Font):
                return _styleFont.HasLocalValue;
            case nameof(Foreground):
                return _styleForeground.HasLocalValue;
            case nameof(HoverBackground):
                return _styleHoverBackground.HasLocalValue;
            case nameof(PressedBackground):
                return _stylePressedBackground.HasLocalValue;
            case nameof(DisabledBackground):
                return _styleDisabledBackground.HasLocalValue;
            case nameof(ShowFocusVisual):
                return _styleShowFocusVisual.HasLocalValue;
            case nameof(FocusedBorder):
                return _styleFocusedBorder.HasLocalValue;
            case nameof(MinWidth):
                return _styleMinWidth.HasLocalValue;
            case nameof(MinHeight):
                return _styleMinHeight.HasLocalValue;
            case nameof(DisabledForeground):
                return _styleDisabledForeground.HasLocalValue;
            case nameof(ToolTip):
                return _styleToolTip.HasLocalValue;
            case nameof(ToolTipContent):
                return _styleToolTipContent.HasLocalValue;
            case nameof(ToolTipDelay):
                return _styleToolTipDelay.HasLocalValue;
            case nameof(ToolTipDuration):
                return _styleToolTipDuration.HasLocalValue;
            case nameof(ToolTipMaxWidth):
                return _styleToolTipMaxWidth.HasLocalValue;
            default:
                return false;
        }
    }

    /// <summary>
    /// Removes a local override and restores the current style value.
    /// </summary>
    /// <param name="property">The name of the style property whose local assignment is removed.</param>
    public virtual void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(IsVisible):
                if (_styleIsVisible.ClearLocal())
                    NotifyPropertyChanged(IsVisibleChangedArgs);
                return;
            case nameof(IsEnabled):
                if (_styleIsEnabled.ClearLocal())
                    NotifyPropertyChanged(IsEnabledChangedArgs);
                return;
            case nameof(IsHitTestVisible):
                if (_styleIsHitTestVisible.ClearLocal())
                    NotifyPropertyChanged(IsHitTestVisibleChangedArgs);
                return;
            case nameof(IsFocusable):
                if (_styleIsFocusable.ClearLocal())
                    NotifyPropertyChanged(IsFocusableChangedArgs);
                return;
            case nameof(ZIndex):
                if (_styleZIndex.ClearLocal())
                    NotifyPropertyChanged(ZIndexChangedArgs);
                return;
            case nameof(TabIndex):
                if (_styleTabIndex.ClearLocal())
                    NotifyPropertyChanged(TabIndexChangedArgs);
                return;
            case nameof(Width):
                if (_styleWidth.ClearLocal())
                    NotifyPropertyChanged(WidthChangedArgs);
                return;
            case nameof(Height):
                if (_styleHeight.ClearLocal())
                    NotifyPropertyChanged(HeightChangedArgs);
                return;
            case nameof(Margin):
                if (_styleMargin.ClearLocal())
                    NotifyPropertyChanged(MarginChangedArgs);
                return;
            case nameof(Padding):
                if (_stylePadding.ClearLocal())
                    NotifyPropertyChanged(PaddingChangedArgs);
                return;
            case nameof(HorizontalAlignment):
                if (_styleHorizontalAlignment.ClearLocal())
                    NotifyPropertyChanged(HorizontalAlignmentChangedArgs);
                return;
            case nameof(VerticalAlignment):
                if (_styleVerticalAlignment.ClearLocal())
                    NotifyPropertyChanged(VerticalAlignmentChangedArgs);
                return;
            case nameof(Opacity):
                if (_styleOpacity.ClearLocal())
                    NotifyPropertyChanged(OpacityChangedArgs);
                return;
            case nameof(Background):
                if (_styleBackground.ClearLocal())
                    NotifyBrushChanged(BackgroundChangedArgs);
                return;
            case nameof(Border):
                if (_styleBorder.ClearLocal())
                    NotifyBrushChanged(BorderChangedArgs);
                return;
            case nameof(BorderThickness):
                if (_styleBorderThickness.ClearLocal())
                    NotifyPropertyChanged(BorderThicknessChangedArgs);
                return;
            case nameof(FontName):
                if (_styleFontName.ClearLocal())
                    NotifyPropertyChanged(FontNameChangedArgs);
                return;
            case nameof(FontRenderingMode):
                if (_styleFontRenderingMode.ClearLocal())
                    NotifyPropertyChanged(FontRenderingModeChangedArgs);
                return;
            case nameof(FontSize):
                if (_styleFontSize.ClearLocal())
                    NotifyPropertyChanged(FontSizeChangedArgs);
                return;
            case nameof(FontWeight):
                if (_styleFontWeight.ClearLocal())
                    NotifyPropertyChanged(FontWeightChangedArgs);
                return;
            case nameof(FontStyle):
                if (_styleFontStyle.ClearLocal())
                    NotifyPropertyChanged(FontStyleChangedArgs);
                return;
            case nameof(Font):
                bool wasLocal = _styleFont.HasLocalValue;
                if (_styleFont.ClearLocal() || wasLocal && _styleFont.Value is not null)
                    NotifyPropertyChanged(FontChangedArgs);
                return;
            case nameof(Foreground):
                if (_styleForeground.ClearLocal())
                    NotifyBrushChanged(ForegroundChangedArgs);
                return;
            case nameof(HoverBackground):
                if (_styleHoverBackground.ClearLocal())
                    NotifyBrushChanged(HoverBackgroundChangedArgs);
                return;
            case nameof(PressedBackground):
                if (_stylePressedBackground.ClearLocal())
                    NotifyBrushChanged(PressedBackgroundChangedArgs);
                return;
            case nameof(DisabledBackground):
                if (_styleDisabledBackground.ClearLocal())
                    NotifyBrushChanged(DisabledBackgroundChangedArgs);
                return;
            case nameof(ShowFocusVisual):
                if (_styleShowFocusVisual.ClearLocal())
                    NotifyPropertyChanged(ShowFocusVisualChangedArgs);
                return;
            case nameof(FocusedBorder):
                if (_styleFocusedBorder.ClearLocal())
                    NotifyBrushChanged(FocusedBorderChangedArgs);
                return;
            case nameof(MinWidth):
                if (_styleMinWidth.ClearLocal())
                    NotifyPropertyChanged(MinWidthChangedArgs);
                return;
            case nameof(MinHeight):
                if (_styleMinHeight.ClearLocal())
                    NotifyPropertyChanged(MinHeightChangedArgs);
                return;
            case nameof(DisabledForeground):
                if (_styleDisabledForeground.ClearLocal())
                    NotifyBrushChanged(DisabledForegroundChangedArgs);
                return;
            case nameof(ToolTip):
                if (_styleToolTip.ClearLocal())
                    NotifyPropertyChanged(ToolTipChangedArgs);
                return;
            case nameof(ToolTipContent):
                {
                    StyleProperty<Control?> candidate = _styleToolTipContent;
                    bool changed = candidate.ClearLocal();
                    CommitToolTipContent(candidate, changed);
                    return;
                }

            case nameof(ToolTipDelay):
                if (_styleToolTipDelay.ClearLocal())
                    NotifyPropertyChanged(ToolTipDelayChangedArgs);
                return;
            case nameof(ToolTipDuration):
                if (_styleToolTipDuration.ClearLocal())
                    NotifyPropertyChanged(ToolTipDurationChangedArgs);
                return;
            case nameof(ToolTipMaxWidth):
                if (_styleToolTipMaxWidth.ClearLocal())
                    NotifyPropertyChanged(ToolTipMaxWidthChangedArgs);
                return;
            default:
                throw new ArgumentException("Unknown style property.", nameof(property));
        }
    }

    /// <summary>
    /// Resets styled properties to their default values while preserving local overrides.
    /// </summary>
    protected virtual void ResetStyledValues()
    {
        if (_styleIsVisible.BeginStyle(true))
            NotifyPropertyChanged(IsVisibleChangedArgs);
        if (_styleIsEnabled.BeginStyle(true))
            NotifyPropertyChanged(IsEnabledChangedArgs);
        if (_styleIsHitTestVisible.BeginStyle(true))
            NotifyPropertyChanged(IsHitTestVisibleChangedArgs);
        if (_styleIsFocusable.BeginStyle(false))
            NotifyPropertyChanged(IsFocusableChangedArgs);
        if (_styleZIndex.BeginStyle(0))
            NotifyPropertyChanged(ZIndexChangedArgs);
        if (_styleTabIndex.BeginStyle(0))
            NotifyPropertyChanged(TabIndexChangedArgs);
        if (_styleWidth.BeginStyle(null))
            NotifyPropertyChanged(WidthChangedArgs);
        if (_styleHeight.BeginStyle(null))
            NotifyPropertyChanged(HeightChangedArgs);
        if (_styleMargin.BeginStyle(Insets2.Zero))
            NotifyPropertyChanged(MarginChangedArgs);
        if (_stylePadding.BeginStyle(Insets2.Zero))
            NotifyPropertyChanged(PaddingChangedArgs);
        if (_styleHorizontalAlignment.BeginStyle(LayoutAlignment.Stretch))
            NotifyPropertyChanged(HorizontalAlignmentChangedArgs);
        if (_styleVerticalAlignment.BeginStyle(LayoutAlignment.Stretch))
            NotifyPropertyChanged(VerticalAlignmentChangedArgs);
        if (_styleOpacity.BeginStyle(1f))
            NotifyPropertyChanged(OpacityChangedArgs);
        if (_styleBackground.BeginStyle(Color.Transparent.ToBrush()))
            NotifyBrushChanged(BackgroundChangedArgs);
        if (_styleBorder.BeginStyle(Color.Transparent.ToBrush()))
            NotifyBrushChanged(BorderChangedArgs);
        if (_styleBorderThickness.BeginStyle(0f))
            NotifyPropertyChanged(BorderThicknessChangedArgs);
        if (_styleFontName.BeginStyle(null))
            NotifyPropertyChanged(FontNameChangedArgs);
        if (_styleFontRenderingMode.BeginStyle(null))
            NotifyPropertyChanged(FontRenderingModeChangedArgs);
        if (_styleFontSize.BeginStyle(null))
            NotifyPropertyChanged(FontSizeChangedArgs);
        if (_styleFontWeight.BeginStyle(null))
            NotifyPropertyChanged(FontWeightChangedArgs);
        if (_styleFontStyle.BeginStyle(null))
            NotifyPropertyChanged(FontStyleChangedArgs);
        if (_styleFont.BeginStyle(null))
            NotifyPropertyChanged(FontChangedArgs);
        if (_styleForeground.BeginStyle(Color.White.ToBrush()))
            NotifyBrushChanged(ForegroundChangedArgs);
        if (_styleHoverBackground.BeginStyle(Color.Transparent.ToBrush()))
            NotifyBrushChanged(HoverBackgroundChangedArgs);
        if (_stylePressedBackground.BeginStyle(Color.Transparent.ToBrush()))
            NotifyBrushChanged(PressedBackgroundChangedArgs);
        if (_styleDisabledBackground.BeginStyle(Color.Transparent.ToBrush()))
            NotifyBrushChanged(DisabledBackgroundChangedArgs);
        if (_styleShowFocusVisual.BeginStyle(true))
            NotifyPropertyChanged(ShowFocusVisualChangedArgs);
        if (_styleFocusedBorder.BeginStyle(Color.Transparent.ToBrush()))
            NotifyBrushChanged(FocusedBorderChangedArgs);
        if (_styleMinWidth.BeginStyle(0f))
            NotifyPropertyChanged(MinWidthChangedArgs);
        if (_styleMinHeight.BeginStyle(0f))
            NotifyPropertyChanged(MinHeightChangedArgs);
        if (_styleDisabledForeground.BeginStyle(new Color(97, 113, 133).ToBrush()))
            NotifyBrushChanged(DisabledForegroundChangedArgs);
        if (_styleToolTip.BeginStyle(string.Empty))
            NotifyPropertyChanged(ToolTipChangedArgs);
        if (_styleToolTipContent.BeginStyle(null))
            NotifyPropertyChanged(ToolTipContentChangedArgs);
        if (_styleToolTipDelay.BeginStyle(0.5f))
            NotifyPropertyChanged(ToolTipDelayChangedArgs);
        if (_styleToolTipDuration.BeginStyle(6f))
            NotifyPropertyChanged(ToolTipDurationChangedArgs);
        if (_styleToolTipMaxWidth.BeginStyle(320f))
            NotifyPropertyChanged(ToolTipMaxWidthChangedArgs);
    }

    /// <summary>
    /// Begins a new frame and updates frame-specific state.
    /// </summary>
    internal virtual void BeginFrame()
    {
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected virtual void CommitStyledValues()
    {
        if (_styleIsVisible.CommitStyle())
            NotifyPropertyChanged(IsVisibleChangedArgs);
        if (_styleIsEnabled.CommitStyle())
            NotifyPropertyChanged(IsEnabledChangedArgs);
        if (_styleIsHitTestVisible.CommitStyle())
            NotifyPropertyChanged(IsHitTestVisibleChangedArgs);
        if (_styleIsFocusable.CommitStyle())
            NotifyPropertyChanged(IsFocusableChangedArgs);
        if (_styleZIndex.CommitStyle())
            NotifyPropertyChanged(ZIndexChangedArgs);
        if (_styleTabIndex.CommitStyle())
            NotifyPropertyChanged(TabIndexChangedArgs);
        if (_styleWidth.CommitStyle())
            NotifyPropertyChanged(WidthChangedArgs);
        if (_styleHeight.CommitStyle())
            NotifyPropertyChanged(HeightChangedArgs);
        if (_styleMargin.CommitStyle())
            NotifyPropertyChanged(MarginChangedArgs);
        if (_stylePadding.CommitStyle())
            NotifyPropertyChanged(PaddingChangedArgs);
        if (_styleHorizontalAlignment.CommitStyle())
            NotifyPropertyChanged(HorizontalAlignmentChangedArgs);
        if (_styleVerticalAlignment.CommitStyle())
            NotifyPropertyChanged(VerticalAlignmentChangedArgs);
        if (_styleOpacity.CommitStyle())
            NotifyPropertyChanged(OpacityChangedArgs);
        if (_styleBackground.CommitStyle())
            NotifyBrushChanged(BackgroundChangedArgs);
        if (_styleBorder.CommitStyle())
            NotifyBrushChanged(BorderChangedArgs);
        if (_styleBorderThickness.CommitStyle())
            NotifyPropertyChanged(BorderThicknessChangedArgs);
        if (_styleFontName.CommitStyle())
            NotifyPropertyChanged(FontNameChangedArgs);
        if (_styleFontRenderingMode.CommitStyle())
            NotifyPropertyChanged(FontRenderingModeChangedArgs);
        if (_styleFontSize.CommitStyle())
            NotifyPropertyChanged(FontSizeChangedArgs);
        if (_styleFontWeight.CommitStyle())
            NotifyPropertyChanged(FontWeightChangedArgs);
        if (_styleFontStyle.CommitStyle())
            NotifyPropertyChanged(FontStyleChangedArgs);
        if (_styleFont.CommitStyle())
            NotifyPropertyChanged(FontChangedArgs);
        if (_styleForeground.CommitStyle())
            NotifyBrushChanged(ForegroundChangedArgs);
        if (_styleHoverBackground.CommitStyle())
            NotifyBrushChanged(HoverBackgroundChangedArgs);
        if (_stylePressedBackground.CommitStyle())
            NotifyBrushChanged(PressedBackgroundChangedArgs);
        if (_styleDisabledBackground.CommitStyle())
            NotifyBrushChanged(DisabledBackgroundChangedArgs);
        if (_styleShowFocusVisual.CommitStyle())
            NotifyPropertyChanged(ShowFocusVisualChangedArgs);
        if (_styleFocusedBorder.CommitStyle())
            NotifyBrushChanged(FocusedBorderChangedArgs);
        if (_styleMinWidth.CommitStyle())
            NotifyPropertyChanged(MinWidthChangedArgs);
        if (_styleMinHeight.CommitStyle())
            NotifyPropertyChanged(MinHeightChangedArgs);
        if (_styleDisabledForeground.CommitStyle())
            NotifyBrushChanged(DisabledForegroundChangedArgs);
        if (_styleToolTip.CommitStyle())
            NotifyPropertyChanged(ToolTipChangedArgs);
        StyleProperty<Control?> tooltipCandidate = _styleToolTipContent;
        bool tooltipChanged = tooltipCandidate.CommitStyle();
        CommitToolTipContent(tooltipCandidate, tooltipChanged);
        if (_styleToolTipDelay.CommitStyle())
            NotifyPropertyChanged(ToolTipDelayChangedArgs);
        if (_styleToolTipDuration.CommitStyle())
            NotifyPropertyChanged(ToolTipDurationChangedArgs);
        if (_styleToolTipMaxWidth.CommitStyle())
            NotifyPropertyChanged(ToolTipMaxWidthChangedArgs);
    }
}
