using Sachssoft.Engine.Resources;
using Sachssoft.Engine.Resources.Sources;
using Sachssoft.Engine.Services.Platform;
using System;
using System.Collections.Generic;
using System.IO;

namespace Sachssoft.Engine;

/// <summary>Provides persistent application settings using an explicitly supplied serializer.</summary>
/// <remarks>Settings are owned by the application thread. The serializer and filesystem service are borrowed.</remarks>
public sealed class GameSettings : IGameSettings
{
    /// <summary>Stores the filesystem service used for persistent writes.</summary>
    private readonly IFileSystemService _fileSystem;

    /// <summary>Stores the format-specific settings serializer.</summary>
    private readonly IGameSettingsSerializer _serializer;

    /// <summary>Stores the current setting values.</summary>
    private Dictionary<string, object?> _values = new(StringComparer.Ordinal);

    /// <summary>Stores the most recent invalid settings error.</summary>
    private InvalidDataException? _lastLoadError;

    /// <summary>Stores the file-backed resource source.</summary>
    private ResourceSourceBase _source;

    /// <summary>Initializes settings from a file-backed resource source.</summary>
    /// <param name="source">The local file resource source used to read the settings file.</param>
    /// <param name="fileSystem">The filesystem service used for writing settings.</param>
    /// <param name="serializer">The serializer for the settings format.</param>
    public GameSettings(ResourceSourceBase source, IFileSystemService fileSystem, IGameSettingsSerializer serializer)
    {
        _fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
        _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        _ = GetFilePath(source);
        _source = source;
    }

    /// <summary>Initializes settings in the platform-specific application data directory.</summary>
    /// <param name="fileSystem">The platform filesystem service.</param>
    /// <param name="serializer">The selected settings serializer.</param>
    /// <param name="applicationName">A single directory name identifying the application.</param>
    /// <param name="fileName">The settings file name.</param>
    public GameSettings(IFileSystemService fileSystem, IGameSettingsSerializer serializer, string applicationName, string fileName = "settings.json")
        : this(CreateSource(fileSystem, applicationName, fileName), fileSystem, serializer)
    {
    }

    /// <inheritdoc/>
    public ResourceSourceBase Source
    {
        get => _source;
        set
        {
            _ = GetFilePath(value);
            _source = value;
        }
    }

    /// <summary>Gets the last invalid-data error encountered while loading settings, or null if none occurred.</summary>
    public InvalidDataException? LastLoadError => _lastLoadError;

    /// <inheritdoc/>
    public void Load()
    {
        string path = GetFilePath(_source);
        _lastLoadError = null;

        if (!_fileSystem.IsFileExists(path))
        {
            _values.Clear();
            return;
        }

        try
        {
            using Stream stream = _source.GetStream();
            var loaded = _serializer.Deserialize(stream);
            _values = new Dictionary<string, object?>(loaded, StringComparer.Ordinal);
        }
        catch (InvalidDataException error)
        {
            _lastLoadError = error;
            _values.Clear();
        }
    }

    /// <inheritdoc/>
    public void Save()
    {
        string path = GetFilePath(_source);
        string parent = Path.GetDirectoryName(path) ?? throw new InvalidOperationException("The settings path has no parent directory.");
        _fileSystem.CreateDirectory(parent);
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";

        try
        {
            using (Stream stream = _fileSystem.CreateFile(temporary))
            {
                _serializer.Serialize(stream, _values);

                if (stream is FileStream file)
                    file.Flush(flushToDisk: true);
                else
                    stream.Flush();
            }

            if (_lastLoadError is not null && _fileSystem.IsFileExists(path))
            {
                string backup = path + "." + Guid.NewGuid().ToString("N") + ".invalid";
                using Stream input = _fileSystem.OpenFile(path);
                using Stream output = _fileSystem.CreateFile(backup);
                input.CopyTo(output);

                if (output is FileStream file)
                    file.Flush(flushToDisk: true);
                else
                    output.Flush();
            }

            _fileSystem.ReplaceFile(temporary, path);
            _lastLoadError = null;
        }
        finally
        {
            if (_fileSystem.IsFileExists(temporary))
                _fileSystem.DeleteFile(temporary);
        }
    }

    /// <inheritdoc/>
    public T? GetValue<T>(string key) => GetValue(key, default(T));

    /// <summary>Gets a setting of the requested type, with an explicit default when unavailable.</summary>
    /// <typeparam name="T">The expected setting type.</typeparam>
    /// <param name="key">The setting identifier.</param>
    /// <param name="fallback">The default used when the setting is absent or incompatible.</param>
    /// <returns>The stored value or the supplied default.</returns>
    public T? GetValue<T>(string key, T? fallback)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (!_values.TryGetValue(key, out object? value))
            return fallback;

        if (value is T typed)
            return typed;

        if (value is string name && typeof(T).IsEnum && Enum.TryParse(typeof(T), name, false, out object? parsed) && parsed is T result)
            return result;

        return value is null && default(T) is null ? default : fallback;
    }

    /// <inheritdoc/>
    public void SetValue<T>(string key, T? value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        _values[key] = value is Enum enumeration ? enumeration.ToString() : value;
    }

    /// <summary>Creates a file resource source in the platform application data directory.</summary>
    /// <param name="fileSystem">The platform filesystem service.</param>
    /// <param name="applicationName">The application directory name.</param>
    /// <param name="fileName">The settings file name.</param>
    /// <returns>The file resource source for the application settings.</returns>
    private static LocalFileSource CreateSource(IFileSystemService fileSystem, string applicationName, string fileName)
    {
        ArgumentNullException.ThrowIfNull(fileSystem);
        ValidateName(applicationName, nameof(applicationName));
        ValidateName(fileName, nameof(fileName));
        string directory = fileSystem.GetSpecialDirectory(SpecialDirectories.Application);
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        return new LocalFileSource(fileSystem.CombinePath(directory, applicationName, fileName));
    }

    /// <summary>Resolves the absolute local path for a file-backed settings source.</summary>
    /// <param name="source">The resource source to check.</param>
    /// <returns>The absolute file path.</returns>
    private static string GetFilePath(ResourceSourceBase source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (source is not LocalFileSource { FilePath: { } path } || string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Settings require a local file resource source.", nameof(source));

        return Path.GetFullPath(path);
    }

    /// <summary>Validates that a storage name identifies a single path component.</summary>
    /// <param name="name">The name to validate.</param>
    /// <param name="parameter">The associated parameter name.</param>
    private static void ValidateName(string name, string parameter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name, parameter);

        if (name is "." or ".." || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            name.Contains('/') || name.Contains('\\') || Path.IsPathRooted(name))
            throw new ArgumentException("A single path component is required.", parameter);
    }
}
