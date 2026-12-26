using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

/// <summary>Displays a passive horizontal or vertical separator.</summary>
public sealed partial class Separator : Control
{
    /// <summary>Cached notification for changes to the separator orientation.</summary>
    private static readonly PropertyChangedEventArgs OrientationArgs = new(nameof(Orientation));

    /// <summary>Stores the separator orientation and its local and styled values.</summary>
    private StyleProperty<Orientation> _styleOrientation = new(Orientation.Horizontal);

    /// <summary>Creates a non-interactive separator.</summary>
    public Separator()
    {
        IsHitTestVisible = false;
        IsFocusable = false;
    }

    /// <summary>Gets or sets the direction of the separator line.</summary>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation
    {
        get => _styleOrientation.Value;
        set
        {
            if (_styleOrientation.SetLocal(value))
                NotifyPropertyChanged(OrientationArgs);
        }
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(Separator);

    /// <inheritdoc/>
    protected override bool DrawsDecoration => false;

    /// <inheritdoc/>
    protected override Size2 MeasureOverride(ControlLayoutContext context, Size2 available) => Orientation == Orientation.Horizontal ? new Size2(24, 3) : new Size2(3, 24);

    /// <inheritdoc/>
    protected override void OnDraw(ControlDrawContext context)
    {
        Bounds2 b = ContentBounds;
        var line = new Bounds2(b.X - Bounds.X, b.Y - Bounds.Y, b.Width, b.Height);

        if (line.Width > 0 && line.Height > 0 && !context.DrawSkinPart(this, "Line", line))
            context.FillRectangle(line, Foreground);
    }

    /// <inheritdoc/>
    public override void ApplyStyle(Style style)
    {
        base.ApplyStyle(style);

        foreach (var entry in style.Values)
        {
            switch (entry.Key)
            {
                case nameof(Orientation):
                    if (_styleOrientation.Apply(Converters.Convert<Orientation>("Orientation", entry.Value)))
                        NotifyPropertyChanged(OrientationArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property == nameof(Orientation) ? _styleOrientation.HasLocalValue : base.IsStyleLocal(property);

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        if (property == nameof(Orientation))
        {
            if (_styleOrientation.ClearLocal())
                NotifyPropertyChanged(OrientationArgs);
        }
        else
            base.ResetStyleProperty(property);
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
        _styleOrientation.BeginStyle(Orientation.Horizontal);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();

        if (_styleOrientation.CommitStyle())
            NotifyPropertyChanged(OrientationArgs);
    }
}
