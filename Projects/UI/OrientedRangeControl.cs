using Sachssoft.Engine;
using System;
using System.ComponentModel;

namespace Sachssoft.Engine.Controls;

/// <summary>Provides orientation for range controls that support horizontal and vertical layouts.</summary>
public abstract partial class OrientedRangeControl : RangeControl
{
    /// <summary>Identifies changes to the orientation.</summary>
    private static readonly PropertyChangedEventArgs OrientationChangedArgs = new(nameof(Orientation));

    /// <summary>Stores the styled or locally assigned orientation.</summary>
    private StyleProperty<Orientation> _styleOrientation = new(Orientation.Horizontal);

    /// <summary>Gets or sets the horizontal or vertical layout direction; defaults to horizontal.</summary>
    [StyleProperty(Category = "Layout")]
    public Orientation Orientation
    {
        get => _styleOrientation.Value;
        set
        {
            if (_styleOrientation.SetLocal(value))
                NotifyPropertyChanged(OrientationChangedArgs);
        }
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(PropertyChangedEventArgs notification)
    {
        if (notification.PropertyName == nameof(Orientation))
            RefreshVisualBrushes();

        base.OnPropertyChanged(notification);
    }

    /// <summary>Validates the range and the selected horizontal or vertical orientation.</summary>
    /// <exception cref="InvalidOperationException">The configured range or orientation is invalid.</exception>
    protected override void ValidateRange()
    {
        base.ValidateRange();
        if (Orientation is not (Orientation.Horizontal or Orientation.Vertical))
            throw new InvalidOperationException("Invalid control range orientation.");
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
                        NotifyPropertyChanged(OrientationChangedArgs);
                    break;
            }
        }
    }

    /// <inheritdoc/>
    internal override bool IsStyleLocal(string property) => property == nameof(Orientation)
        ? _styleOrientation.HasLocalValue
        : base.IsStyleLocal(property);

    /// <inheritdoc/>
    public override void ResetStyleProperty(string property)
    {
        if (property == nameof(Orientation))
        {
            if (_styleOrientation.ClearLocal())
                NotifyPropertyChanged(OrientationChangedArgs);
            return;
        }

        base.ResetStyleProperty(property);
    }

    /// <inheritdoc/>
    protected override void ResetStyledValues()
    {
        base.ResetStyledValues();
        if (_styleOrientation.BeginStyle(Orientation.Horizontal))
            NotifyPropertyChanged(OrientationChangedArgs);
    }

    /// <inheritdoc/>
    protected override void CommitStyledValues()
    {
        base.CommitStyledValues();
        if (_styleOrientation.CommitStyle())
            NotifyPropertyChanged(OrientationChangedArgs);
    }
}
