using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Collections;
using Sachssoft.Engine.Input;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Input;

namespace Sachssoft.Engine.Controls;

public sealed partial class TimelineControl
{
    /// <summary>Gets or sets the logical height of each track row. Local assignments override styling.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The logical size is outside its supported range.</exception>
    [StyleProperty(Category = "Layout")]
    public float TrackHeight
    {
        get => _styleTrackHeight.Value;
        set
        {
            ValidateSizeValue(value, 12, 1024);
            if (_styleTrackHeight.SetLocal(value))
                NotifyPropertyChanged(TrackHeightArgs);
        }
    }

    /// <summary>Gets or sets the logical height of the time ruler. Local assignments override styling.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The logical size is outside its supported range.</exception>
    [StyleProperty(Category = "Layout")]
    public float RulerHeight
    {
        get => _styleRulerHeight.Value;
        set
        {
            ValidateSizeValue(value, 12, 256);
            if (_styleRulerHeight.SetLocal(value))
                NotifyPropertyChanged(RulerHeightArgs);
        }
    }

    /// <summary>Gets or sets the logical width reserved for row captions; zero hides captions. Local assignments override styling.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The logical size is outside its supported range.</exception>
    [StyleProperty(Category = "Layout")]
    public float TrackHeaderWidth
    {
        get => _styleTrackHeaderWidth.Value;
        set
        {
            ValidateSizeValue(value, 0, 4096);
            if (_styleTrackHeaderWidth.SetLocal(value))
                NotifyPropertyChanged(TrackHeaderWidthArgs);
        }
    }

    /// <summary>Gets or sets the logical hit width of a visible resize handle. Local assignments override styling.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The logical size is outside its supported range.</exception>
    [StyleProperty(Category = "Layout")]
    public float ResizeHandleWidth
    {
        get => _styleResizeHandleWidth.Value;
        set
        {
            ValidateSizeValue(value, 1, 24);
            if (_styleResizeHandleWidth.SetLocal(value))
                NotifyPropertyChanged(ResizeHandleWidthArgs);
        }
    }

    /// <summary>Gets or sets the default block fill color. Local assignments override styling.</summary>
    [StyleProperty(Category = "Appearance")]
    public Color ItemBackground
    {
        get => _styleItemBackground.Value;
        set
        {
            if (_styleItemBackground.SetLocal(value))
                NotifyPropertyChanged(ItemBackgroundArgs);
        }
    }

    /// <summary>Gets or sets the fill color of the selected block. Local assignments override styling.</summary>
    [StyleProperty(Category = "Appearance")]
    public Color SelectedItemBackground
    {
        get => _styleSelectedItemBackground.Value;
        set
        {
            if (_styleSelectedItemBackground.SetLocal(value))
                NotifyPropertyChanged(SelectedItemBackgroundArgs);
        }
    }

    /// <summary>Gets or sets the row separator and time grid color. Local assignments override styling.</summary>
    [StyleProperty(Category = "Appearance")]
    public Color GridColor
    {
        get => _styleGridColor.Value;
        set
        {
            if (_styleGridColor.SetLocal(value))
                NotifyPropertyChanged(GridColorArgs);
        }
    }

    /// <summary>Gets or sets the playhead and ruler indicator color. Local assignments override styling.</summary>
    [StyleProperty(Category = "Appearance")]
    public Color PlayheadColor
    {
        get => _stylePlayheadColor.Value;
        set
        {
            if (_stylePlayheadColor.SetLocal(value))
                NotifyPropertyChanged(PlayheadColorArgs);
        }
    }

    /// <summary>Gets the observable rows. Block changes propagate through their owning row.</summary>
    public TrackableCollection<TimelineTrack> Tracks => _tracks;

    /// <summary>Gets the independent scrollbar controlling horizontal time navigation.</summary>
    public ScrollBar HorizontalScrollBar => _horizontalScrollBar;

    /// <summary>Gets the independent scrollbar controlling vertical row navigation.</summary>
    public ScrollBar VerticalScrollBar => _verticalScrollBar;

    /// <summary>Gets the timeline body in absolute logical coordinates.</summary>
    public Bounds2 PlotBounds => _plot;

    /// <summary>Gets whether a block is currently being moved or resized.</summary>
    public bool IsEditing => _editItem is not null;

    /// <summary>Gets whether an edit completed during the current workspace frame.</summary>
    public bool WasEditCompleted => _wasEditCompleted;

    /// <summary>Gets the currently selected row, including row-header-only selection.</summary>
    public TimelineTrack? SelectedTrack => _selectedTrack;

    /// <summary>Gets or sets the selected block; null clears selection.</summary>
    /// <exception cref="ArgumentException">The block is not contained in this timeline.</exception>
    public TimelineItem? SelectedItem
    {
        get => _selectedItem;
        set
        {
            TimelineTrack? track = null;
            if (value is not null)
            {
                foreach (var candidate in Tracks)
                    if (candidate.Items.Contains(value)) { track = candidate; break; }
                if (track is null) throw new ArgumentException("The item must belong to this timeline.", nameof(value));
            }
            if (!ReferenceEquals(value, _selectedItem)) FinishInteraction(true);
            Select(track, value);
        }
    }

    /// <summary>Gets or sets the positive finite editing range end in seconds. Existing blocks are not truncated.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The end is nonfinite or shorter than MinimumItemDuration.</exception>
    public double Duration
    {
        get => _duration;
        set
        {
            if (!double.IsFinite(value) || value < MinimumItemDuration) throw new ArgumentOutOfRangeException(nameof(value));
            if (_duration == value) return;
            FinishInteraction(true);
            SetNotify(ref _duration, value, DurationArgs);
            Time = Math.Min(Time, value);
            ViewStart = _viewStart;
        }
    }

    /// <summary>Gets or sets the playhead time in seconds, clamped to the editing range.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied time is nonfinite.</exception>
    public double Time
    {
        get => _time;
        set
        {
            if (!double.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value));
            if (SetNotify(ref _time, Math.Clamp(value, 0, Duration), TimeArgs)) TimeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Gets or sets logical units per second, constrained to the supported zoom limits.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The zoom is nonfinite or outside the supported range.</exception>
    public float PixelsPerSecond
    {
        get => _pixelsPerSecond;
        set
        {
            ValidateSizeValue(value, MinimumPixelsPerSecond, MaximumPixelsPerSecond);
            if (_pixelsPerSecond == value) return;
            FinishInteraction(true);
            SetNotify(ref _pixelsPerSecond, value, PixelsPerSecondArgs);
            ViewStart = _viewStart;
        }
    }

    /// <summary>Gets or sets the leftmost visible time, clamped to the scrollable range.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied time is nonfinite.</exception>
    public double ViewStart
    {
        get => _viewStart;
        set
        {
            if (!double.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value));
            SetNotify(ref _viewStart, Math.Clamp(value, 0, MaximumViewStart), ViewStartArgs);
        }
    }

    /// <summary>Gets or sets the vertical logical scroll offset, clamped to the row extent.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The supplied offset is nonfinite.</exception>
    public float VerticalOffset
    {
        get => _verticalOffset;
        set
        {
            if (!float.IsFinite(value)) throw new ArgumentOutOfRangeException(nameof(value));
            SetNotify(ref _verticalOffset, Math.Clamp(value, 0, MaximumVerticalOffset), VerticalOffsetArgs);
        }
    }

    /// <summary>Gets or sets the finite nonnegative edit snap interval in seconds; zero disables snapping.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The interval is negative or nonfinite.</exception>
    public double SnapInterval
    {
        get => _snapInterval;
        set
        {
            if (!double.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value));
            SetNotify(ref _snapInterval, value, SnapIntervalArgs);
        }
    }

    /// <summary>Gets or sets the shortest interactively resized duration, between zero and Duration.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The minimum is nonpositive, nonfinite, or larger than Duration.</exception>
    public double MinimumItemDuration
    {
        get => _minimumItemDuration;
        set
        {
            if (!double.IsFinite(value) || value <= 0 || value > Duration) throw new ArgumentOutOfRangeException(nameof(value));
            SetNotify(ref _minimumItemDuration, value, MinimumItemDurationArgs);
        }
    }

    /// <summary>Gets or sets whether blocks are read-only; navigation, seeking, and playback remain available.</summary>
    public bool IsReadOnly
    {
        get => _isReadOnly;
        set
        {
            if (value) FinishInteraction(true);
            SetNotify(ref _isReadOnly, value, IsReadOnlyArgs);
        }
    }

    /// <summary>Gets or sets whether Update advances the preview playhead using the supplied elapsed time.</summary>
    public bool IsPlaying
    {
        get => _isPlaying;
        set => SetNotify(ref _isPlaying, value, IsPlayingArgs);
    }

    /// <summary>Gets or sets whether preview playback wraps to the start at Duration.</summary>
    public bool Loop
    {
        get => _loop;
        set => SetNotify(ref _loop, value, LoopArgs);
    }

    /// <summary>Gets or sets the finite positive preview speed, up to 1000 times normal playback.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The speed is nonpositive, nonfinite, or exceeds 1000.</exception>
    public double PlaybackRate
    {
        get => _playbackRate;
        set
        {
            if (!double.IsFinite(value) || value <= 0 || value > 1000) throw new ArgumentOutOfRangeException(nameof(value));
            SetNotify(ref _playbackRate, value, PlaybackRateArgs);
        }
    }

    /// <summary>Gets or sets the optional command executed once after a changed edit completes.</summary>
    public ICommand? Command
    {
        get => _command;
        set => SetNotify(ref _command, value, CommandArgs);
    }

    /// <summary>Gets or sets the command parameter; null supplies the completed TimelineEditEventArgs snapshot.</summary>
    public object? CommandParameter
    {
        get => _commandParameter;
        set => SetNotify(ref _commandParameter, value, CommandParameterArgs);
    }

    /// <inheritdoc/>
    protected override string DefaultStyleName => nameof(TimelineControl);

    /// <summary>Gets the cached visible block geometry.</summary>
    internal IReadOnlyList<TimelineItemLayout> VisibleItems => _visibleItems;

    /// <summary>Gets the cached visible row headers.</summary>
    internal IReadOnlyList<TimelineTrackLayout> VisibleTracks => _visibleTracks;

    /// <summary>Gets the cached ruler tick positions and text.</summary>
    internal IReadOnlyList<TimelineTick> Ticks => _ticks;

    /// <summary>Gets the prepared font line height.</summary>
    internal float LineHeight => _lineHeight;

    /// <summary>Gets the visible duration corresponding to the body width.</summary>
    private double VisibleDuration => _plot.Width / (double)PixelsPerSecond;

    /// <summary>Gets the largest horizontal time offset.</summary>
    private double MaximumViewStart => Math.Max(0, Duration - VisibleDuration);

    /// <summary>Gets the largest vertical logical scroll offset.</summary>
    private float MaximumVerticalOffset => (float)Math.Max(0, (double)Tracks.Count * TrackHeight - _plot.Height);
}
