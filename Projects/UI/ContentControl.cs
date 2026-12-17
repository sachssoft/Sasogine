using Sachssoft.Engine;
using System;

namespace Sachssoft.Engine.Controls;

/// <summary>
/// Presents a control directly or displays an object's text representation.
/// </summary>
public partial class ContentControl : ContainerControl
{
    /// <summary>Identifies changes to horizontal content alignment.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ContentHorizontalAlignmentChangedArgs = new(nameof(ContentHorizontalAlignment));

    /// <summary>Identifies changes to the presented child.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ContentPresenterChangedArgs = new(nameof(ContentPresenter));

    /// <summary>Identifies changes to source content.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ContentStorageArgs = new(nameof(Content));

    /// <summary>Identifies changes to vertical content alignment.</summary>
    private static readonly System.ComponentModel.PropertyChangedEventArgs ContentVerticalAlignmentChangedArgs = new(nameof(ContentVerticalAlignment));

    /// <summary>Tracks the last prepared content presenter.</summary>
    private ChangeTracker<Control?> _content;

    /// <summary>Stores the owned control presenting the source content.</summary>
    private Control? _contentPresenter;

    /// <summary>Stores the styled or locally assigned horizontal content alignment.</summary>
    private StyleProperty<LayoutAlignment> _styleContentHorizontalAlignment = new(LayoutAlignment.Center);

    /// <summary>Stores the styled or locally assigned vertical content alignment.</summary>
    private StyleProperty<LayoutAlignment> _styleContentVerticalAlignment = new(LayoutAlignment.Center);

    /// <summary>Retains the text presenter used for non-control content.</summary>
    private TextBlock? _textPresenter;

    /// <summary>Stores the original content object.</summary>
    private object? _storedContent;

    /// <summary>
    /// Creates a content host.
    /// </summary>
    public ContentControl() : base()
    {
    }

    /// <inheritdoc/>
    public override void Add(Control child)
    {
        ArgumentNullException.ThrowIfNull(child);
        ValidateChild(child);
        Content = child;
    }

    /// <inheritdoc/>
    public override void Remove(Control child)
    {
        ArgumentNullException.ThrowIfNull(child);

        if (ReferenceEquals(ContentPresenter, child))
            Content = null;
    }

    /// <inheritdoc/>
    public override void Clear() => Content = null;

    /// <summary>Creates the retained text presenter used for non-control content.</summary>
    /// <param name="text">The initial converted content text.</param>
    /// <returns>A text presenter initialized with the supplied text.</returns>
    protected virtual TextBlock CreateTextPresenter(string text) => new TextBlock { Text = text };

    /// <inheritdoc/>
    internal override void Prepare()
    {
        base.Prepare();
        Control? next = ContentPresenter;

        if (next is not null)
            PresentOwnedChild(next, ShowsContent);

        if (_content.WasEnsured && ReferenceEquals(_content.NewValue, next))
            return;
        _content.EnsureChange(next);
    }

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available)
    {
        if (!ShowsContent || ContentPresenter is not Control child)
            return Size2.Zero;
        child.Measure(context, available);
        return child.DesiredSize;
    }

    /// <inheritdoc/>
    protected override void ArrangeOverride(Bounds2 bounds)
    {
        if (!IsAlignment(ContentHorizontalAlignment) || !IsAlignment(ContentVerticalAlignment))
            throw new InvalidOperationException("Invalid content alignment.");

        if (!ShowsContent || ContentPresenter is not Control child)
            return;
        float w = ContentHorizontalAlignment == LayoutAlignment.Stretch ? bounds.Width : MathF.Min(bounds.Width, child.DesiredSize.Width);
        float h = ContentVerticalAlignment == LayoutAlignment.Stretch ? bounds.Height : MathF.Min(bounds.Height, child.DesiredSize.Height);
        static float Offset(float space, LayoutAlignment align) => align == LayoutAlignment.Center ? space / 2 : align == LayoutAlignment.End ? space : 0;
        child.Arrange(new Bounds2(bounds.X + Offset(bounds.Width - w, ContentHorizontalAlignment), bounds.Y + Offset(bounds.Height - h, ContentVerticalAlignment), w, h), true);
    }

    /// <summary>
    /// Applies this control's explicit style values without replacing local assignments.
    /// </summary>
    /// <param name="style">The style containing the values to apply.</param>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);

        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(ContentHorizontalAlignment):
                    if (_styleContentHorizontalAlignment.Apply(Converters.Convert<LayoutAlignment>("LayoutAlignment", entry.Value)))
                        NotifyPropertyChanged(ContentHorizontalAlignmentChangedArgs);
                    break;
                case nameof(ContentVerticalAlignment):
                    if (_styleContentVerticalAlignment.Apply(Converters.Convert<LayoutAlignment>("LayoutAlignment", entry.Value)))
                        NotifyPropertyChanged(ContentVerticalAlignmentChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property)
    {
        switch (property)
        {
            case nameof(ContentHorizontalAlignment):
                return _styleContentHorizontalAlignment.HasLocalValue;
            case nameof(ContentVerticalAlignment):
                return _styleContentVerticalAlignment.HasLocalValue;
            default:
                return base.IsStyleLocal(property);
        }
    }

    /// <summary>
    /// Removes a local override and restores the current style value.
    /// </summary>
    /// <param name="property">The name of the style property to reset.</param>
    public override void ResetStyleProperty(string property)
    {
        switch (property)
        {
            case nameof(ContentHorizontalAlignment):
                if (_styleContentHorizontalAlignment.ClearLocal())
                    NotifyPropertyChanged(ContentHorizontalAlignmentChangedArgs);
                return;
            case nameof(ContentVerticalAlignment):
                if (_styleContentVerticalAlignment.ClearLocal())
                    NotifyPropertyChanged(ContentVerticalAlignmentChangedArgs);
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

        if (_styleContentHorizontalAlignment.BeginStyle(LayoutAlignment.Center))
            NotifyPropertyChanged(ContentHorizontalAlignmentChangedArgs);

        if (_styleContentVerticalAlignment.BeginStyle(LayoutAlignment.Center))
            NotifyPropertyChanged(ContentVerticalAlignmentChangedArgs);
    }

    /// <summary>
    /// Commits final style values and notifies once per effective property change.
    /// </summary>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();

        if (_styleContentHorizontalAlignment.CommitStyle())
            NotifyPropertyChanged(ContentHorizontalAlignmentChangedArgs);

        if (_styleContentVerticalAlignment.CommitStyle())
            NotifyPropertyChanged(ContentVerticalAlignmentChangedArgs);
    }
}
