using System;
using System.Diagnostics;

namespace Sachssoft.Engine.Graphics.Rendering;

/// <summary>Schedules rendering opportunities using monotonic timestamps.</summary>
internal sealed class FrameRateLimiter
{
    /// <summary>Indicates whether a deadline has been established.</summary>
    private bool _initialized;

    /// <summary>Stores the configured interval in stopwatch ticks.</summary>
    private double _interval;

    /// <summary>Stores the next rendering deadline in stopwatch ticks.</summary>
    private double _nextTimestamp;

    /// <summary>Stores the maximum requested frame rate.</summary>
    private int _maximumFrameRate;

    /// <summary>Gets or sets the maximum frame rate. Zero disables the explicit limit.</summary>
    public int MaximumFrameRate
    {
        get => _maximumFrameRate;
        set
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(value));

            if (_maximumFrameRate == value)
                return;

            _maximumFrameRate = value;
            _interval = value == 0 ? 0d : (double)Stopwatch.Frequency / value;
            _initialized = false;
        }
    }

    /// <summary>Determines whether a rendering opportunity is due.</summary>
    /// <param name="timestamp">The current monotonic stopwatch timestamp.</param>
    /// <returns>True when a frame is due or the limit is disabled.</returns>
    public bool TryBeginFrame(long timestamp)
    {
        if (_maximumFrameRate == 0)
            return true;

        if (!_initialized)
        {
            _initialized = true;
            _nextTimestamp = timestamp + _interval;
            return true;
        }

        if (timestamp < _nextTimestamp)
            return false;

        double next = _nextTimestamp + _interval;
        _nextTimestamp = next > timestamp ? next : timestamp + _interval;
        return true;
    }
}
