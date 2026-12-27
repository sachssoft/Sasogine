using System;
using System.IO;

namespace Sachssoft.Engine.Services.Platform;

/// <summary>Provides standard local filesystem access using platform data directories.</summary>
public sealed class LocalFileSystemService : IFileSystemService
{
    /// <inheritdoc/>
    public string GetSpecialDirectory(SpecialDirectories directory)
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string data = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (OperatingSystem.IsMacOS() || OperatingSystem.IsIOS())
            data = Path.Combine(home, "Library", "Application Support");

        return directory switch
        {
            SpecialDirectories.Cache => OperatingSystem.IsMacOS() || OperatingSystem.IsIOS()
                ? Path.Combine(home, "Library", "Caches")
                : Path.Combine(data, "Cache"),
            SpecialDirectories.Temporary => Path.GetTempPath(),
            SpecialDirectories.Application => data,
            SpecialDirectories.User => home,
            _ => throw new ArgumentOutOfRangeException(nameof(directory))
        };
    }

    /// <inheritdoc/>
    public string CombinePath(string path, params string[] paths)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(paths);

        foreach (string part in paths)
            path = Path.Combine(path, part);

        return path;
    }

    /// <inheritdoc/>
    public bool IsDirectoryExists(string path) => Directory.Exists(path);

    /// <inheritdoc/>
    public bool IsFileExists(string filePath) => File.Exists(filePath);

    /// <inheritdoc/>
    public void CreateDirectory(string path) => Directory.CreateDirectory(path);

    /// <inheritdoc/>
    public void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, recursive: true);
    }

    /// <inheritdoc/>
    public void DeleteFile(string filePath) => File.Delete(filePath);

    /// <inheritdoc/>
    public Stream CreateFile(string filePath) => new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None);

    /// <inheritdoc/>
    public Stream OpenFile(string filePath) => new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

    /// <inheritdoc/>
    public void ReplaceFile(string temporaryPath, string destinationPath) => File.Move(temporaryPath, destinationPath, overwrite: true);
}
