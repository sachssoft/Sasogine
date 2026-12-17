using Sachssoft.Engine;

namespace Sachssoft.Engine.Controls;

/// <summary>A bordered group using shared header and content presentation.</summary>
public partial class GroupBox : HeaderContentControl
{
    /// <summary>Identifies changes to HeaderHeight.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs HeaderHeightArgs = new(nameof(HeaderHeight));

    /// <summary>Stores the arranged bounds of the body content.</summary>
    private Bounds2 _body;

    /// <summary>Stores the styled or locally assigned minimum header height.</summary>
    private StyleProperty<float> _HeaderHeight = new(30);

    /// <summary>Creates an empty bordered group.</summary>
    public GroupBox() : this(new ContentControl { ContentHorizontalAlignment = LayoutAlignment.Start })
    {
    }

    /// <summary>Creates a bordered group with a specialized header host.</summary>
    /// <param name = "headerHost">The unowned control presenting header data.</param>
    protected GroupBox(ContentControl headerHost) : base(headerHost)
    {
        ReserveChild(headerHost);
    }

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

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        if (!context.DrawSkinPart(this, "Background", LocalBounds))
        {
            context.FillRectangle(LocalBounds, Background);
            context.StrokeRectangle(LocalBounds, BorderColor, MathF.Max(1, BorderThickness));
        }
    }

    /// <inheritdoc/>
    protected override void OnHeaderContentChanged()
    {
        if (Workspace is Workspace workspace)
            workspace.Mutate(() => PresentOwnedChild(HeaderHost, HeaderContent is not null));
        else
            PresentOwnedChild(HeaderHost, HeaderContent is not null);
    }

    /// <inheritdoc/>
    internal override void Prepare()
    {
        base.Prepare();
        PresentOwnedChild(HeaderHost, HeaderContent is not null);
    }

    /// <inheritdoc/>
    internal override Bounds2 GetChildClip(Control child) => ReferenceEquals(child, HeaderHost) ? ContentBounds : _body;

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        if (!float.IsFinite(HeaderHeight) || HeaderHeight < 0)
            throw new InvalidOperationException("HeaderHeight must be finite and nonnegative.");
        if (HeaderContent is not null)
            HeaderHost.Measure(context, available);
        Size2 content = base.MeasureOverride(context, new Size2(available.Width, MathF.Max(0, available.Height - EffectiveHeaderHeight)));
        return new Size2(MathF.Max(HeaderContent is null ? 0 : HeaderHost.DesiredSize.Width, content.Width), EffectiveHeaderHeight + content.Height);
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 bounds)
    {
        float height = MathF.Min(bounds.Height, EffectiveHeaderHeight);
        if (HeaderContent is not null)
            HeaderHost.Arrange(new Bounds2(bounds.X, bounds.Y, bounds.Width, height), true);
        _body = new Bounds2(bounds.X, bounds.Y + height, bounds.Width, MathF.Max(0, bounds.Height - height));
        base.ArrangeOverride(_body);
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);
        foreach (var entry in style.Values)
            switch (entry.Key)
            {
                case nameof(HeaderHeight):
                    if (_HeaderHeight.Apply(Converters.Convert<float>("Single", entry.Value)))
                        NotifyPropertyChanged(HeaderHeightArgs);
                    break;
            }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property switch
    {
        nameof(HeaderHeight) => _HeaderHeight.HasLocalValue,
        _ => base.IsStyleLocal(property)
    };

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(HeaderHeight):
                if (_HeaderHeight.ClearLocal())
                    NotifyPropertyChanged(HeaderHeightArgs);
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
        _HeaderHeight.BeginStyle(30);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_HeaderHeight.CommitStyle())
            NotifyPropertyChanged(HeaderHeightArgs);
    }
}
