using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using Sachssoft.Engine.Controls.Brushes;

namespace Sachssoft.Engine.Controls.Styling;

/// <summary>Stores named, borrowed brushes for UI skins and application styles.</summary>
/// <remarks>Local registrations take precedence over the active skin. The registry does not own textures or dispose brushes.</remarks>
public sealed class BrushRegistry
{
    /// <summary>Provides monotonically increasing mutation stamps across registries.</summary>
    private static long _globalRevision;

    /// <summary>Stores explicitly registered brushes by their case-sensitive names.</summary>
    private readonly Dictionary<string, Brush> _brushes = new(StringComparer.Ordinal);

    /// <summary>References the current skin's registry, if one is active.</summary>
    private BrushRegistry? _fallback;

    /// <summary>Stores the last local mutation stamp.</summary>
    private long _revision;

    /// <summary>Gets the latest mutation stamp of local entries or active skin entries.</summary>
    internal long Revision => Math.Max(_revision, _fallback?.Revision ?? 0L);

    /// <summary>Gets the number of effective brush names, including the active skin.</summary>
    public int Count
    {
        get
        {
            int count = _brushes.Count;

            if (_fallback is not null)
            {
                foreach (string key in _fallback.Keys)
                {
                    if (!_brushes.ContainsKey(key))
                        count++;
                }
            }

            return count;
        }
    }

    /// <summary>Gets the effective brush names without duplicate entries.</summary>
    public IEnumerable<string> Keys => EnumerateKeys();

    /// <summary>Gets a registered brush, preferring a local registration over the active skin.</summary>
    /// <param name="key">The case-sensitive brush name.</param>
    /// <exception cref="KeyNotFoundException">The name is not registered.</exception>
    public Brush this[string key] => TryGet(key, out Brush? brush)
        ? brush
        : throw new KeyNotFoundException($"Unknown brush '{key}'.");

    /// <summary>Registers a new local brush without replacing an existing local registration.</summary>
    /// <param name="key">The case-sensitive brush name.</param>
    /// <param name="brush">The borrowed brush instance.</param>
    public void Register(string key, Brush brush)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(brush);
        _brushes.Add(key, brush);
        MarkChanged();
    }

    /// <summary>Registers or replaces a local brush. Assigning the same local instance leaves the revision unchanged.</summary>
    /// <param name="key">The case-sensitive brush name.</param>
    /// <param name="brush">The borrowed brush instance.</param>
    public void Set(string key, Brush brush)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(brush);
        if (_brushes.TryGetValue(key, out Brush? current) && ReferenceEquals(current, brush))
            return;

        _brushes[key] = brush;
        MarkChanged();
    }

    /// <summary>Resolves a local brush or a brush from the active skin.</summary>
    /// <param name="key">The case-sensitive brush name.</param>
    /// <param name="brush">The resolved instance, or null when the name is absent.</param>
    /// <returns>Whether a brush was found.</returns>
    public bool TryGet(string key, [NotNullWhen(true)] out Brush? brush)
    {
        if (_brushes.TryGetValue(key, out brush))
            return true;

        if (_fallback is not null)
            return _fallback.TryGet(key, out brush);

        return false;
    }

    /// <summary>Removes a local registration, revealing the skin brush of the same name if present.</summary>
    /// <param name="key">The case-sensitive brush name.</param>
    /// <returns>Whether a local registration was removed.</returns>
    public bool Remove(string key)
    {
        if (!_brushes.Remove(key))
            return false;

        MarkChanged();
        return true;
    }

    /// <summary>Removes all local registrations without affecting the active skin.</summary>
    public void Clear()
    {
        if (_brushes.Count == 0)
            return;

        _brushes.Clear();
        MarkChanged();
    }

    /// <summary>Changes the borrowed skin registry without replacing application registrations.</summary>
    /// <param name="fallback">The active skin registry, or null.</param>
    /// <exception cref="InvalidOperationException">The fallback would introduce a cycle.</exception>
    internal void SetFallback(BrushRegistry? fallback)
    {
        if (ReferenceEquals(_fallback, fallback))
            return;

        for (BrushRegistry? current = fallback; current is not null; current = current._fallback)
            if (ReferenceEquals(current, this))
                throw new InvalidOperationException("Cyclic brush registry fallback.");

        _fallback = fallback;
        MarkChanged();
    }

    /// <summary>Replaces local entries with the prepared brush set.</summary>
    /// <param name="source">The registry containing the replacement entries.</param>
    internal void ReplaceLocal(BrushRegistry source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (ReferenceEquals(this, source))
            return;

        if (_brushes.Count == source._brushes.Count)
        {
            bool unchanged = true;
            foreach (var entry in source._brushes)
                if (!_brushes.TryGetValue(entry.Key, out Brush? current) || !ReferenceEquals(current, entry.Value))
                {
                    unchanged = false;
                    break;
                }

            if (unchanged)
                return;
        }

        _brushes.Clear();

        foreach (var entry in source._brushes)
            _brushes.Add(entry.Key, entry.Value);

        MarkChanged();
    }

    /// <summary>Marks an effective brush registration change.</summary>
    private void MarkChanged() => _revision = Interlocked.Increment(ref _globalRevision);

    /// <summary>Enumerates local names followed by unshadowed skin names.</summary>
    /// <returns>The effective brush names.</returns>
    private IEnumerable<string> EnumerateKeys()
    {
        foreach (string key in _brushes.Keys)
            yield return key;

        if (_fallback is not null)
        {
            foreach (string key in _fallback.Keys)
            {
                if (!_brushes.ContainsKey(key))
                    yield return key;
            }
        }
    }
}
