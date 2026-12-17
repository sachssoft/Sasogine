using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine.Gameplay.Curves;
using Sachssoft.Engine.Input;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Sachssoft.Engine.Controls;

public partial class CurveControl
{
    /// <summary>
    /// Gets or sets the optional command notified after a completed edit.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public System.Windows.Input.ICommand? Command { get => ConfigCommand; set => ConfigCommand = value; }

    /// <summary>
    /// Gets or sets the completion parameter; null uses the displayed CurveBase.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public  object? CommandParameter
    {
        get => ConfigCommandParameter;
        set => ConfigCommandParameter = value;
    }

    /// <summary>
    /// Gets the displayed source; null assignment restores the control's editable default.
    /// </summary>
    [StyleProperty(Category = "Content")]
    public CurveBase Curve
    {
        get
        {
            return ConfigCurve ?? ConfigDefaultCurve;
        }

        set => ConfigCurve = value;
    }

    /// <summary>
    /// Gets the editable source or null when displaying an ordinary CurveBase.
    /// </summary>
    public EditableCurve? EditableCurve => Curve as EditableCurve;

    /// <summary>
    /// Gets or sets an optional interpolation override.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public CurveInterpolation? Interpolation
    {
        get => ConfigInterpolation;
        set
        {
            if (value is not (null or CurveInterpolation.Step or CurveInterpolation.Linear or CurveInterpolation.Monotone))
                throw new ArgumentOutOfRangeException(nameof(value));
            if (_dragging || _panning)
                EndInteraction(true, true);
            if (EditableCurve is EditableCurve model && value is CurveInterpolation mode && model.Interpolation != mode && !IsReadOnly)
            {
                var before = Snapshot(model);
                ConfigInterpolation = value;
                model.Interpolation = mode;
                Commit(model, before);
            }
            else
                ConfigInterpolation = value;
        }
    }

    /// <summary>
    /// Gets effective read-only mode; ordinary CurveBase sources are previews.
    /// </summary>
    [StyleProperty(Category = "Interaction")]
    public  bool IsReadOnly
    {
        get => ConfigIsReadOnly || EditableCurve is null;
        set => ConfigIsReadOnly = value;
    }

    /// <summary>
    /// Gets or sets the selected point, or -1.
    /// </summary>
    [StyleProperty(Category = "Behavior", Min = -1, Step = 1)]
    public int SelectedIndex
    {
        get => EditableCurve is EditableCurve model && ConfigSelectedIndex >= 0 && ConfigSelectedIndex < model.Points.Count ? ConfigSelectedIndex : -1;
        set
        {
            if (value < -1 || value >= (EditableCurve?.Points.Count ?? 0))
                throw new ArgumentOutOfRangeException(nameof(value));
            ConfigSelectedIndex = value;
            NotifySelection();
        }
    }

    /// <summary>
    /// Gets the plot area in root logical coordinates.
    /// </summary>
    public Bounds2 PlotBounds => _plot;

    /// <summary>
    /// Gets whether a point is being dragged.
    /// </summary>
    public bool IsEditing => _dragging;

    /// <summary>
    /// Gets whether an undo operation is available.
    /// </summary>
    public bool CanUndo => !IsReadOnly && !_dragging && _undo.Count > 0;

    /// <summary>
    /// Gets whether a redo operation is available.
    /// </summary>
    public bool CanRedo => !IsReadOnly && !_dragging && _redo.Count > 0;

    /// <summary>
    /// Gets whether the last sampling pass found nonfinite source values.
    /// </summary>
    public bool HasInvalidSamples { get; private set; }

    /// <inheritdoc/>
    protected override string DefaultStyleName => "CurveControl";

    internal bool ConfigIsReadOnly
    {
        get => _styleIsReadOnly.Value;
        set
        {
            if (_styleIsReadOnly.SetLocal(value))
                NotifyPropertyChanged(IsReadOnlyChangedArgs);
        }
    }

    internal int ConfigSelectedIndex
    {
        get => _styleSelectedIndex.Value;
        set
        {
            if (_styleSelectedIndex.SetLocal(value))
                NotifyPropertyChanged(SelectedIndexChangedArgs);
        }
    }

    internal System.Windows.Input.ICommand? ConfigCommand
    {
        get => _styleCommand.Value;
        set
        {
            if (_styleCommand.SetLocal(value))
                NotifyPropertyChanged(CommandChangedArgs);
        }
    }

    internal object? ConfigCommandParameter
    {
        get => _styleCommandParameter.Value;
        set
        {
            if (_styleCommandParameter.SetLocal(value))
                NotifyPropertyChanged(CommandParameterChangedArgs);
        }
    }

    internal Sachssoft.Engine.Gameplay.Curves.CurveBase? ConfigCurve
    {
        get => _styleCurve.Value;
        set
        {
            if (_styleCurve.SetLocal(value))
                NotifyPropertyChanged(CurveChangedArgs);
        }
    }

    internal CurveInterpolation? ConfigInterpolation
    {
        get => _styleInterpolation.Value;
        set
        {
            if (_styleInterpolation.SetLocal(value))
                NotifyPropertyChanged(InterpolationChangedArgs);
        }
    }

    internal bool ConfigShowGrid
    {
        get => _styleShowGrid.Value;
        set
        {
            if (_styleShowGrid.SetLocal(value))
                NotifyPropertyChanged(ShowGridChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets ShowGrid; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public bool ShowGrid { get => ConfigShowGrid; set => ConfigShowGrid = value; }

    internal bool ConfigShowPoints
    {
        get => _styleShowPoints.Value;
        set
        {
            if (_styleShowPoints.SetLocal(value))
                NotifyPropertyChanged(ShowPointsChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets ShowPoints; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public bool ShowPoints { get => ConfigShowPoints; set => ConfigShowPoints = value; }

    internal float ConfigSnapX
    {
        get => _styleSnapX.Value;
        set
        {
            if (_styleSnapX.SetLocal(value))
                NotifyPropertyChanged(SnapXChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets SnapX; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public float SnapX { get => ConfigSnapX; set => ConfigSnapX = value; }

    internal float ConfigSnapY
    {
        get => _styleSnapY.Value;
        set
        {
            if (_styleSnapY.SetLocal(value))
                NotifyPropertyChanged(SnapYChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets SnapY; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public float SnapY { get => ConfigSnapY; set => ConfigSnapY = value; }

    internal float ConfigCurveLineThickness
    {
        get => _styleCurveLineThickness.Value;
        set
        {
            if (_styleCurveLineThickness.SetLocal(value))
                NotifyPropertyChanged(CurveLineThicknessChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets CurveLineThickness; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public  float CurveLineThickness
    {
        get => ConfigCurveLineThickness;
        set => ConfigCurveLineThickness = value;
    }

    internal float ConfigPointRadius
    {
        get => _stylePointRadius.Value;
        set
        {
            if (_stylePointRadius.SetLocal(value))
                NotifyPropertyChanged(PointRadiusChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets PointRadius; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public float PointRadius { get => ConfigPointRadius; set => ConfigPointRadius = value; }

    internal Color ConfigCurveColor
    {
        get => _styleCurveColor.Value;
        set
        {
            if (_styleCurveColor.SetLocal(value))
                NotifyPropertyChanged(CurveColorChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets CurveColor; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Color CurveColor { get => ConfigCurveColor; set => ConfigCurveColor = value; }

    internal Color ConfigPointColor
    {
        get => _stylePointColor.Value;
        set
        {
            if (_stylePointColor.SetLocal(value))
                NotifyPropertyChanged(PointColorChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets PointColor; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Color PointColor { get => ConfigPointColor; set => ConfigPointColor = value; }

    internal Vector2 ConfigCurveViewMinimum
    {
        get => _styleCurveViewMinimum.Value;
        set
        {
            if (_styleCurveViewMinimum.SetLocal(value))
                NotifyPropertyChanged(CurveViewMinimumChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets CurveViewMinimum; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public  Vector2 CurveViewMinimum
    {
        get => ConfigCurveViewMinimum;
        set => ConfigCurveViewMinimum = value;
    }

    internal Vector2 ConfigCurveViewMaximum
    {
        get => _styleCurveViewMaximum.Value;
        set
        {
            if (_styleCurveViewMaximum.SetLocal(value))
                NotifyPropertyChanged(CurveViewMaximumChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets CurveViewMaximum; a local assignment overrides the style.
    /// </summary>
    [StyleProperty(Category = "Behavior")]
    public  Vector2 CurveViewMaximum
    {
        get => ConfigCurveViewMaximum;
        set => ConfigCurveViewMaximum = value;
    }

    internal EditableCurve ConfigDefaultCurve => _defaultCurve;

    /// <summary>
    /// Gets or sets the value for DefaultCurve.
    /// </summary>
    public EditableCurve DefaultCurve { get => ConfigDefaultCurve; }

    internal Color ConfigGridColor
    {
        get => _gridColor.Value;
        set
        {
            if (_gridColor.SetLocal(value))
                NotifyPropertyChanged(GridColorChangedArgs);
        }
    }

    /// <summary>
    /// Gets or sets the curve grid color.
    /// </summary>
    [StyleProperty(Category = "Appearance")]
    public Color GridColor { get => ConfigGridColor; set => ConfigGridColor = value; }
}
