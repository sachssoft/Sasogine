using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Sachssoft.Engine.Graphics.Textures;

namespace Sachssoft.Engine.Controls.Styling;

/// <summary>Stores named, borrowed texture regions for UI skins and application styles.</summary>
/// <remarks>Local registrations take precedence over the active skin. The registry does not own textures or dispose regions.</remarks>
public sealed class TextureRegionRegistry
{
    /// <summary>Stores explicitly registered regions by their case-sensitive names.</summary>
    private readonly Dictionary<string, ITextureRegion> _regions = new(StringComparer.Ordinal);

    /// <summary>References the current skin's registry, if one is active.</summary>
    private TextureRegionRegistry? _fallback;

    /// <summary>Gets the number of effective region names, including the active skin.</summary>
    public int Count
    {
        get
        {
            int count = _regions.Count;

            if (_fallback is not null)
            {
                foreach (string key in _fallback.Keys)
                {
                    if (!_regions.ContainsKey(key))
                        count++;
                }
            }

            return count;
        }
    }

    /// <summary>Gets the effective region names without duplicate entries.</summary>
    public IEnumerable<string> Keys => EnumerateKeys();

    /// <summary>Gets a registered region, preferring a local registration over the active skin.</summary>
    /// <param name="key">The case-sensitive region name.</param>
    /// <exception cref="KeyNotFoundException">The name is not registered.</exception>
    public ITextureRegion this[string key] => TryGet(key, out ITextureRegion? region)
        ? region
        : throw new KeyNotFoundException($"Unknown texture region '{key}'.");

    /// <summary>Registers a new local region without replacing an existing local registration.</summary>
    /// <param name="key">The case-sensitive region name.</param>
    /// <param name="region">The borrowed region instance.</param>
    public void Register(string key, ITextureRegion region)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(region);
        _regions.Add(key, region);
    }

    /// <summary>Registers or replaces a local region.</summary>
    /// <param name="key">The case-sensitive region name.</param>
    /// <param name="region">The borrowed region instance.</param>
    public void Set(string key, ITextureRegion region)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(region);
        _regions[key] = region;
    }

    /// <summary>Resolves a local region or a region from the active skin.</summary>
    /// <param name="key">The case-sensitive region name.</param>
    /// <param name="region">The resolved instance, or null when the name is absent.</param>
    /// <returns>Whether a region was found.</returns>
    public bool TryGet(string key, [NotNullWhen(true)] out ITextureRegion? region)
    {
        if (_regions.TryGetValue(key, out region))
            return true;

        if (_fallback is not null)
            return _fallback.TryGet(key, out region);

        return false;
    }

    /// <summary>Removes a local registration, revealing the skin region of the same name if present.</summary>
    /// <param name="key">The case-sensitive region name.</param>
    /// <returns>Whether a local registration was removed.</returns>
    public bool Remove(string key) => _regions.Remove(key);

    /// <summary>Removes all local registrations without affecting the active skin.</summary>
    public void Clear() => _regions.Clear();

    /// <summary>Changes the borrowed skin registry without replacing application registrations.</summary>
    /// <param name="fallback">The active skin registry, or null.</param>
    internal void SetFallback(TextureRegionRegistry? fallback)
    {
        _fallback = fallback;
    }

    /// <summary>Replaces local entries with the prepared region set.</summary>
    /// <param name="source">The registry containing the replacement entries.</param>
    internal void ReplaceLocal(TextureRegionRegistry source)
    {
        _regions.Clear();

        foreach (var entry in source._regions)
            _regions.Add(entry.Key, entry.Value);
    }

    /// <summary>Enumerates local names followed by unshadowed skin names.</summary>
    /// <returns>The effective region names.</returns>
    private IEnumerable<string> EnumerateKeys()
    {
        foreach (string key in _regions.Keys)
            yield return key;

        if (_fallback is not null)
        {
            foreach (string key in _fallback.Keys)
            {
                if (!_regions.ContainsKey(key))
                    yield return key;
            }
        }
    }
}
