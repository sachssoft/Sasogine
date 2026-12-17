
using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace Sachssoft.Engine.Controls;

public abstract partial class FileDialog
{
    /// <summary>
    /// Gets the collection of custom favorite folders.
    /// System favorite folders are managed separately.
    /// </summary>
    public IList<FileDialogLocation> FavoriteFolders => _favoriteFolders;

    /// <summary>
    /// Gets the collection of custom drive locations.
    /// </summary>
    public IList<FileDialogLocation> Drives => _drives;

    /// <summary>
    /// Gets or sets whether standard system folders are displayed
    /// alongside custom favorite folders.
    /// </summary>
    public bool UseSystemFavorites
    {
        get => _useSystemFavorites;
        set => SetNotify(ref _useSystemFavorites, value, SystemFavoritesArgs);
    }

    /// <summary>
    /// Gets or sets whether local system drives are displayed
    /// alongside custom drive locations.
    /// </summary>
    public bool UseSystemDrives
    {
        get => _useSystemDrives;
        set => SetNotify(ref _useSystemDrives, value, SystemDrivesArgs);
    }

    /// <summary>
    /// Gets the list control displaying favorite folders.
    /// </summary>
    public ListBox FavoritesList => _sidebar.Favorites;

    /// <summary>
    /// Gets the list control displaying drive locations.
    /// </summary>
    public ListBox DrivesList => _sidebar.Drives;

    /// <summary>
    /// Gets the currently selected file or directory path,
    /// or <see langword="null"/> when no selection has been accepted.
    /// </summary>
    public string? SelectedPath
    {
        get;
        private set;
    }

    /// <summary>
    /// Gets the full path of the current directory.
    /// </summary>
    public string CurrentDirectory => _directory?.FullPath ?? string.Empty;

    /// <summary>
    /// Gets the current error or status message.
    /// </summary>
    public string ErrorText => _status.Text;

    /// <summary>
    /// Gets the list control displaying directory entries.
    /// </summary>
    public ListBox FileList => _list;

    /// <summary>Gets the confirmation button for individual content, style and size customization.</summary>
    public Button ConfirmButton => _confirm;

    /// <summary>Gets the cancellation button for individual content, style and size customization.</summary>
    public Button CancelButton => _cancel;

    /// <summary>
    /// Gets the text box used to enter or display the selected file name.
    /// </summary>
    public TextBox FileNameBox => _name;

    /// <summary>
    /// Gets or sets the initial directory displayed when the dialog opens.
    /// </summary>
    public string InitialDirectory
    {
        get => ConfigInitialDirectory;
        set => ConfigInitialDirectory = value;
    }

    /// <summary>
    /// Gets the collection of file filters available in the dialog.
    /// </summary>
    public IList<FileDialogFilter> Filters => ConfigFilters;

    /// <summary>
    /// Gets a value indicating whether the dialog selects directories
    /// instead of files.
    /// </summary>
    protected abstract bool SelectsDirectory { get; }

    /// <summary>Gets the effective file system provider from the override, workspace or local fallback.</summary>
    private IFileDialogProvider Provider =>
        ConfigProvider ?? Workspace?.Registry.FileSystem ?? new LocalFileDialogProvider();

    /// <summary>Gets or sets the stored initial directory and notifies listeners.</summary>
    internal string ConfigInitialDirectory
    {
        get => _storedInitialDirectory;
        set => SetNotify(ref _storedInitialDirectory, value, InitialDirectoryStorageArgs);
    }

    /// <summary>Gets the lazily created owned filter collection.</summary>
    internal IList<FileDialogFilter> ConfigFilters =>
        _ownedFilters ??= new(this, FiltersCollectionArgs);

    /// <summary>Gets or sets the explicit provider override and notifies listeners.</summary>
    internal IFileDialogProvider? ConfigProvider
    {
        get => _storedProvider;
        set => SetNotify(ref _storedProvider, value, ProviderStorageArgs);
    }
}
