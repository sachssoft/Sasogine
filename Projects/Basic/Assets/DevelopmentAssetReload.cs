using Sachssoft.Engine.Assets.Graphics;
using Sachssoft.Engine.Resources.Sources;
using System;
using System.Collections.Generic;
using System.IO;

namespace Sachssoft.Engine.Assets;

/// <summary>Polls local development assets and reloads changed resources at safe frame boundaries.</summary>
/// <remarks>Create and update this service on the graphics thread. Dispose it before disposing the asset store.</remarks>
public sealed class DevelopmentAssetReload : IDisposable
{
    private readonly AssetStore _store;
    private readonly Dictionary<IAsset, FileState> _states = new();
    private readonly int _threadId = Environment.CurrentManagedThreadId;
    private bool _disposed;
    private TimeSpan _nextPoll;
    private readonly List<IAsset> _removed = new();

    private sealed class FileState
    {
        internal string Path = string.Empty;
        internal (DateTime Time, long Length) Stamp;
        internal TimeSpan StableSince;
        internal bool Pending;
        internal int Attempts;
    }

    /// <summary>Initializes an explicitly enabled development reload service.</summary>
    /// <param name="store">The existing asset store to monitor.</param>
    public DevelopmentAssetReload(AssetStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    /// <summary>Gets the minimum period during which a changed file must remain stable.</summary>
    public TimeSpan Debounce { get; init; } = TimeSpan.FromMilliseconds(250);

    /// <summary>Gets the interval between file checks.</summary>
    public TimeSpan PollInterval { get; init; } = TimeSpan.FromMilliseconds(100);

    /// <summary>Checks local assets and reloads stable changes on the calling graphics thread.</summary>
    /// <param name="elapsed">Monotonically increasing elapsed application time.</param>
    /// <exception cref="InvalidOperationException">Called from a different thread.</exception>
    /// <exception cref="ObjectDisposedException">The service has been disposed.</exception>
    public void Update(TimeSpan elapsed)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (Environment.CurrentManagedThreadId != _threadId)
            throw new InvalidOperationException("Asset reload must run on its owning graphics thread.");

        if (elapsed < _nextPoll) return;
        _nextPoll = elapsed + PollInterval;

        foreach (IAsset asset in _store.Assets)
        {
            if (asset is not (Texture2DAsset or ShaderAsset) ||
                asset.LoaderSource is not LocalFileSource { FilePath: { Length: > 0 } path })
                continue;

            (DateTime Time, long Length) stamp;
            try
            {
                var file = new FileInfo(path);
                if (!file.Exists) continue;
                stamp = (file.LastWriteTimeUtc, file.Length);
            }
            catch (IOException) { continue; }
            catch (UnauthorizedAccessException) { continue; }

            if (!_states.TryGetValue(asset, out var state) || state.Path != path)
            {
                _states[asset] = new FileState { Path = path, Stamp = stamp };
                continue;
            }

            if (state.Stamp != stamp)
            {
                state.Stamp = stamp;
                state.StableSince = elapsed;
                state.Pending = true;
                state.Attempts = 0;
            }

            if (!state.Pending || elapsed - state.StableSince < Debounce)
                continue;

            if (!asset.IsLoaded) continue;
            bool success = asset is Texture2DAsset texture ? texture.TryReload() : ((ShaderAsset)asset).TryReload();
            state.Pending = !success && ++state.Attempts < 3;
            state.StableSince = elapsed;
        }

        _removed.Clear();
        foreach (IAsset asset in _states.Keys)
            if (!System.Linq.Enumerable.Contains(_store.Assets, asset))
                _removed.Add(asset);
        foreach (IAsset asset in _removed)
            _states.Remove(asset);
        _removed.Clear();
    }

    /// <summary>Releases tracked asset references and stops reload processing.</summary>
    public void Dispose()
    {
        _disposed = true;
        _states.Clear();
    }
}
