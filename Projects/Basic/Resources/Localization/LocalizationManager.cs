using Sachssoft.Engine.Assets;
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;

namespace Sachssoft.Engine.Resources.Localization;

/// <summary>
/// Manages localized strings and assets for the active language.
/// </summary>
public sealed class LocalizationManager
{
    /// <summary>Stores all registered language entries by language name.</summary>
    private readonly Dictionary<string, LanguageEntry> _languages =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Provides an empty dictionary when neither language is registered.</summary>
    private readonly LocalizedDictionary _emptyDictionary = new();

    /// <summary>Stores the selected language when one was assigned explicitly.</summary>
    private Language? _currentLanguage;

    /// <summary>Tracks whether further language registrations are allowed.</summary>
    private bool _isClosed;

    /// <summary>
    /// Occurs when the current localization language changes.
    /// </summary>
    public event EventHandler? LanguageChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocalizationManager"/> class.
    /// </summary>
    /// <param name="fallbackLanguage">
    /// The fallback language, or <see langword="null"/> to use English.
    /// </param>
    public LocalizationManager(Language? fallbackLanguage = null)
    {
        FallbackLanguage = fallbackLanguage ?? Languages.English;
    }

    /// <summary>
    /// Gets the fallback language used when localization data is unavailable
    /// for the current language.
    /// </summary>
    public Language FallbackLanguage
    {
        get;
    }

    /// <summary>
    /// Gets or sets the current language used for localization.
    /// </summary>
    /// <remarks>
    /// If no language has been explicitly assigned, the fallback language
    /// is returned.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// The assigned language is <see langword="null"/>.
    /// </exception>
    public Language CurrentLanguage
    {
        get => _currentLanguage ?? FallbackLanguage;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (ReferenceEquals(CurrentLanguage, value))
                return;

            _currentLanguage = value;
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>
    /// Gets a value indicating whether the localization manager
    /// has been closed for further modification.
    /// </summary>
    public bool IsClosed => _isClosed;

    /// <summary>
    /// Gets the localized string dictionary for the current language.
    /// </summary>
    /// <remarks>
    /// If no dictionary exists for the current language, the fallback language
    /// dictionary is returned. If neither exists, an empty dictionary is returned.
    /// </remarks>
    public LocalizedDictionary Entries
    {
        get
        {
            if (TryGetEntry(CurrentLanguage, out LanguageEntry? entry))
                return entry.Dictionary;

            if (!ReferenceEquals(CurrentLanguage, FallbackLanguage) &&
                TryGetEntry(FallbackLanguage, out LanguageEntry? fallback))
            {
                return fallback.Dictionary;
            }

            return _emptyDictionary;
        }
    }

    /// <summary>
    /// Gets the localized asset store for the current language.
    /// </summary>
    /// <remarks>
    /// If no asset store exists for the current language, the fallback language
    /// asset store is returned.
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// No localized assets are registered for either the current language
    /// or the fallback language.
    /// </exception>
    public AssetStore Assets
    {
        get
        {
            if (TryGetEntry(CurrentLanguage, out LanguageEntry? entry))
                return entry.Assets;

            if (!ReferenceEquals(CurrentLanguage, FallbackLanguage) &&
                TryGetEntry(FallbackLanguage, out LanguageEntry? fallback))
            {
                return fallback.Assets;
            }

            throw new InvalidOperationException(
                $"No localized assets are registered for the current language " +
                $"'{CurrentLanguage.Name}' or fallback language '{FallbackLanguage.Name}'.");
        }
    }

    /// <summary>
    /// Resets the current language to the fallback language.
    /// </summary>
    public void ResetLanguage()
    {
        if (_currentLanguage is null)
            return;

        var previousLanguage = _currentLanguage;
        _currentLanguage = null;

        if (!ReferenceEquals(previousLanguage, FallbackLanguage))
            LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Adds localization data for the specified language.
    /// </summary>
    /// <param name="entry">
    /// The language entry to add.
    /// </param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="entry"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The localization manager has already been closed.
    /// </exception>
    public void Add(LanguageEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (_isClosed)
        {
            throw new InvalidOperationException(
                "The localization manager is closed.");
        }

        _languages[entry.Language.Name] = entry;
    }

    /// <summary>Registers a language with a snapshot of multiple dictionaries and its existing asset store.</summary>
    /// <param name="entry">The primary dictionary and asset store for the language.</param>
    /// <param name="additionalDictionaries">Additional dictionaries, including loaded localization asset instances.</param>
    /// <exception cref="ArgumentNullException">An argument or an additional dictionary is null.</exception>
    /// <exception cref="InvalidDataException">A localization key occurs in more than one dictionary.</exception>
    /// <exception cref="InvalidOperationException">Registration is closed.</exception>
    public void Add(LanguageEntry entry, params LocalizedDictionary[] additionalDictionaries)
    {
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(additionalDictionaries);

        if (_isClosed)
            throw new InvalidOperationException("The localization manager is closed.");

        if (additionalDictionaries.Length == 0)
        {
            Add(entry);
            return;
        }

        Add(new LanguageEntry(entry.Language, LocalizedDictionary.Combine(entry.Dictionary, additionalDictionaries), entry.Assets));
    }

    /// <summary>
    /// Determines whether localization data exists for the specified language.
    /// </summary>
    /// <param name="language">
    /// The language to check.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if localization data is registered for the
    /// specified language; otherwise, <see langword="false"/>.
    /// </returns>
    public bool Contains(Language language)
    {
        ArgumentNullException.ThrowIfNull(language);

        return _languages.ContainsKey(language.Name);
    }

    /// <summary>
    /// Attempts to get the localization entry for the specified language.
    /// </summary>
    /// <param name="language">
    /// The language whose entry should be retrieved.
    /// </param>
    /// <param name="entry">
    /// When this method returns, contains the registered language entry
    /// if found; otherwise, <see langword="null"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the language entry was found;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    public bool TryGetEntry(
        Language language,
        [NotNullWhen(true)] out LanguageEntry? entry)
    {
        ArgumentNullException.ThrowIfNull(language);

        return _languages.TryGetValue(language.Name, out entry);
    }

    /// <summary>
    /// Gets a localized string, falling back per key when the active translation is missing.
    /// </summary>
    /// <param name="key">The localization key.</param>
    /// <param name="defaultValue">The value used when neither language provides a translation.</param>
    /// <returns>The resolved translation or <paramref name="defaultValue"/>.</returns>
    public string? GetValue(string key, string? defaultValue = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        return (TryGetEntry(CurrentLanguage, out LanguageEntry? entry) ? entry.Dictionary.GetValue(key) : null)
            ?? (TryGetEntry(FallbackLanguage, out LanguageEntry? fallback) ? fallback.Dictionary.GetValue(key) : null)
            ?? defaultValue;
    }

    /// <summary>Gets the translated text for a typed entry or its invariant fallback.</summary>
    /// <param name="entry">The keyed text entry to resolve.</param>
    /// <returns>The resolved translation or the entry's invariant fallback.</returns>
    public string GetValue(LocalizedTextEntry entry) => GetValue(entry.Key) ?? entry.Fallback;

    /// <summary>Resolves a localized asset source using the active language, fallback language and invariant entry.</summary>
    /// <param name="entry">The typed asset entry to resolve.</param>
    /// <param name="resolve">The factory resolving a source alias, optional provider assembly and resource identifier.</param>
    /// <returns>The resolved resource source or the invariant fallback.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="resolve"/> is null.</exception>
    public ResourceSourceBase GetSource(LocalizedAssetEntry entry, Func<string, string?, string, ResourceSourceBase> resolve)
        => GetSource(CurrentLanguage, entry, resolve);

    /// <summary>Resolves the source to use when registering an asset for a specific language.</summary>
    /// <param name="language">The language whose source to resolve.</param>
    /// <param name="entry">The typed asset key and invariant source.</param>
    /// <param name="resolve">The generated resource source factory.</param>
    /// <returns>The source for the requested language, fallback language, or invariant entry.</returns>
    /// <exception cref="ArgumentNullException">The language or factory is null.</exception>
    public ResourceSourceBase GetSource(Language language, LocalizedAssetEntry entry,
        Func<string, string?, string, ResourceSourceBase> resolve)
    {
        ArgumentNullException.ThrowIfNull(language);
        ArgumentNullException.ThrowIfNull(resolve);
        return (TryGetEntry(language, out LanguageEntry? active) ? active.Dictionary.ResolveAsset(entry.Key, resolve) : null)
            ?? (TryGetEntry(FallbackLanguage, out LanguageEntry? fallback) ? fallback.Dictionary.ResolveAsset(entry.Key, resolve) : null)
            ?? entry.Fallback;
    }

    /// <summary>Registers a localized asset in the specified store using its resolved resource source.</summary>
    /// <param name="store">The store responsible for the asset lifecycle.</param>
    /// <param name="asset">The asset to register.</param>
    /// <param name="entry">The localization entry supplying its source.</param>
    /// <param name="resolve">The generated resource source factory.</param>
    /// <exception cref="ArgumentNullException">A required argument is null.</exception>
    public void AddAsset(AssetStore store, IAsset asset, LocalizedAssetEntry entry,
        Func<string, string?, string, ResourceSourceBase> resolve)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(asset);
        store.Add(asset, GetSource(entry, resolve));
    }

    /// <summary>Finds a registered asset in the active language, with per-identifier fallback.</summary>
    /// <typeparam name="TAsset">The type of asset to find.</typeparam>
    /// <param name="id">The identifier shared by the language variants.</param>
    /// <param name="asset">The selected asset, or null if neither store contains a matching asset.</param>
    /// <returns>Whether a matching asset was found.</returns>
    /// <remarks>The stores retain responsibility for loading, caching and unloading their assets.</remarks>
    public bool TryGetAsset<TAsset>(string id, [NotNullWhen(true)] out TAsset? asset)
        where TAsset : class, IAsset
    {
        ArgumentException.ThrowIfNullOrEmpty(id);

        if (TryGetEntry(CurrentLanguage, out LanguageEntry? active) && active.Assets.TryGet(id, out asset) && asset is not null)
            return true;

        if (TryGetEntry(FallbackLanguage, out LanguageEntry? fallback) &&
            !ReferenceEquals(active, fallback) && fallback.Assets.TryGet(id, out asset) && asset is not null)
        {
            return true;
        }

        asset = null;
        return false;
    }

    /// <summary>
    /// Gets a pluralized string using the rules of the language that supplies the translation.
    /// </summary>
    /// <param name="key">The localization key.</param>
    /// <param name="quantity">The integer quantity used to select the plural form.</param>
    /// <param name="defaultValue">The value used when neither language provides a translation.</param>
    /// <returns>The resolved translation template or <paramref name="defaultValue"/>.</returns>
    public string? GetValue(string key, int quantity, string? defaultValue = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        return (TryGetEntry(CurrentLanguage, out LanguageEntry? entry)
                ? entry.Dictionary.GetValue(key, entry.GetPluralCase(quantity))
                : null)
            ?? (TryGetEntry(FallbackLanguage, out LanguageEntry? fallback)
                ? fallback.Dictionary.GetValue(key, fallback.GetPluralCase(quantity))
                : null)
            ?? defaultValue;
    }

    /// <summary>
    /// Closes registration and the registered dictionaries while keeping language selection available.
    /// </summary>
    internal void Close()
    {
        if (_isClosed)
            return;

        foreach (LanguageEntry entry in _languages.Values)
            entry.Dictionary.Close();

        _isClosed = true;
    }
}
