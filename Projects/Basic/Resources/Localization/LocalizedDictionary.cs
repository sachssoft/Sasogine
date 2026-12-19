using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace Sachssoft.Engine.Resources.Localization;

/// <summary>
/// Stores localized string values and their plural variants.
/// </summary>
public class LocalizedDictionary
{
    private readonly Dictionary<string, Entry> _entries =
        new(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string, (string Source, string? Provider, string Value)> _assets = new(StringComparer.OrdinalIgnoreCase);
    private bool _isClosed;

    private sealed class Entry
    {
        public string? Value { get; init; }

        public IReadOnlyDictionary<LocalizationPluralCase, string?>? PluralCases
        {
            get;
            init;
        }
    }

    /// <summary>
    /// Gets the number of localized entries.
    /// </summary>
    public int Count => _entries.Count;

    /// <summary>
    /// Gets a value indicating whether this dictionary is closed for modifications.
    /// </summary>
    public bool IsClosed => _isClosed;

    /// <summary>
    /// Reads and closes a translation table from a localization XML document.
    /// </summary>
    /// <param name="stream">The XML stream, which remains open.</param>
    /// <returns>A read-only translation table.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> is null.</exception>
    /// <exception cref="XmlException">The document contains invalid or prohibited XML.</exception>
    /// <exception cref="InvalidDataException">The table contains invalid or duplicate entries.</exception>
    public static LocalizedDictionary ReadXml(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        });

        var root = XDocument.Load(reader, LoadOptions.PreserveWhitespace).Root;
        if (root?.Name == "dictionary")
            return ReadDictionary(root);
        if (root is null || root.Name != "localization")
            throw new InvalidDataException("Expected a localization root element.");

        RejectMixedContent(root);
        var dictionary = new LocalizedDictionary();
        foreach (XElement element in root.Elements())
        {
            string? key = (string?)element.Attribute("key");
            if (string.IsNullOrWhiteSpace(key) || dictionary.ContainsKey(key))
                throw new InvalidDataException($"Missing or duplicate localization key '{key}'.");

            if (element.Name == "text")
            {
                dictionary.AddEntry(key, ReadText(element));
            }
            else if (element.Name == "plural")
            {
                dictionary.AddEntry(key, null, ReadPluralForms(element));
            }
            else
            {
                throw new InvalidDataException($"Unknown localization element '{element.Name}'.");
            }
        }

        dictionary.Close();
        return dictionary;
    }

    internal ResourceSourceBase? ResolveAsset(string key, Func<string, string?, string, ResourceSourceBase> resolve)
    {
        return _assets.TryGetValue(key, out var asset) ? resolve(asset.Source, asset.Provider, asset.Value) : null;
    }

    private static LocalizedDictionary ReadDictionary(XElement root)
    {
        if (string.IsNullOrWhiteSpace((string?)root.Attribute("name")) ||
            string.IsNullOrWhiteSpace((string?)root.Attribute("language")))
            throw new InvalidDataException("Dictionary requires name and language attributes.");

        var dictionary = new LocalizedDictionary();
        var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        ReadSection(root);
        dictionary.Close();
        return dictionary;

        void ReadSection(XElement section)
        {
            RejectMixedContent(section);
            foreach (XElement element in section.Elements())
            {
                string? name = ((string?)element.Attribute("name"))?.Trim();
                if (string.IsNullOrEmpty(name))
                    throw new InvalidDataException("Dictionary elements require a name.");

                if (element.Name == "section")
                {
                    ReadSection(element);
                    continue;
                }

                if (element.Name != "item" && element.Name != "asset")
                    throw new InvalidDataException($"Unknown dictionary element '{element.Name}'.");
                if (!keys.Add(name))
                    throw new InvalidDataException($"Duplicate localization key '{name}'.");

                string value = ReadText(element);
                if (element.Name == "item")
                    dictionary.AddEntry(name, value);
                else
                {
                    string? source = ((string?)element.Attribute("source"))?.Trim();
                    string? provider = ((string?)element.Attribute("provider"))?.Trim();
                    if (string.IsNullOrEmpty(source) || provider is { Length: 0 })
                        throw new InvalidDataException($"Invalid resource source for '{name}'.");
                    dictionary._assets.Add(name, (source, provider, value.Trim()));
                }
            }
        }
    }

    /// <summary>
    /// Determines whether the specified key exists.
    /// </summary>
    public bool ContainsKey(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        return _entries.ContainsKey(key);
    }

    /// <summary>
    /// Gets the localized string associated with the specified key.
    /// </summary>
    public string? GetValue(string key, string? defaultValue = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        return _entries.TryGetValue(key, out Entry? entry)
            ? entry.Value ?? defaultValue
            : defaultValue;
    }

    /// <summary>
    /// Gets the localized string associated with the specified key and quantity.
    /// </summary>
    public string? GetValue(
        string key,
        int quantity,
        string? defaultValue = null)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        if (!_entries.TryGetValue(key, out Entry? entry))
            return defaultValue;

        if (entry.PluralCases is null || entry.PluralCases.Count == 0)
            return entry.Value ?? defaultValue;

        LocalizationPluralCase pluralCase =
            ResolvePluralCase(entry.PluralCases, quantity);

        if (entry.PluralCases.TryGetValue(pluralCase, out string? value))
            return value ?? entry.Value ?? defaultValue;

        if (entry.PluralCases.TryGetValue(
            LocalizationPluralCase.Default,
            out value))
        {
            return value ?? entry.Value ?? defaultValue;
        }

        return entry.Value ?? defaultValue;
    }

    /// <summary>
    /// Attempts to get the localized string associated with the specified key.
    /// </summary>
    public bool TryGetValue(string key, out string? value)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        if (_entries.TryGetValue(key, out Entry? entry) &&
            entry.Value is not null)
        {
            value = entry.Value;
            return true;
        }

        value = null;
        return false;
    }

    /// <summary>
    /// Attempts to get the localized string associated with the specified key and quantity.
    /// </summary>
    public bool TryGetValue(string key, int quantity, out string? value)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);

        if (!_entries.ContainsKey(key))
        {
            value = null;
            return false;
        }

        value = GetValue(key, quantity);
        return value is not null;
    }

    /// <summary>
    /// Adds or replaces a localized string entry.
    /// </summary>
    protected void AddEntry(string key, string? value)
    {
        EnsureWritable();
        ArgumentException.ThrowIfNullOrEmpty(key);

        _entries[key] = new Entry
        {
            Value = value
        };
    }

    /// <summary>
    /// Adds or replaces a localized string entry with plural variants.
    /// </summary>
    protected void AddEntry(
        string key,
        string? value,
        IReadOnlyDictionary<LocalizationPluralCase, string?> pluralCases)
    {
        EnsureWritable();
        ArgumentException.ThrowIfNullOrEmpty(key);
        ArgumentNullException.ThrowIfNull(pluralCases);

        _entries[key] = new Entry
        {
            Value = value,
            PluralCases = pluralCases
        };
    }

    /// <summary>
    /// Prevents further modifications to this dictionary.
    /// </summary>
    public void Close()
    {
        _isClosed = true;
    }

    /// <summary>
    /// Gets a translation for a plural category selected by the language.
    /// </summary>
    /// <param name="key">The localization key.</param>
    /// <param name="pluralCase">The category selected by the language's plural rule.</param>
    /// <returns>The selected form, the general form, the plain value, or <see langword="null"/>.</returns>
    internal string? GetValue(string key, LocalizationPluralCase pluralCase)
    {
        if (!_entries.TryGetValue(key, out Entry? entry))
            return null;

        var forms = entry.PluralCases;
        if (forms is not null)
        {
            if (forms.TryGetValue(pluralCase, out string? value) && value is not null)
                return value;

            if (forms.TryGetValue(LocalizationPluralCase.Default, out value) && value is not null)
                return value;
        }

        return entry.Value;
    }

    /// <summary>
    /// Rejects mutations after the dictionary is closed.
    /// </summary>
    private void EnsureWritable()
    {
        if (_isClosed)
            throw new InvalidOperationException(
                "Cannot modify a closed localized dictionary.");
    }

    /// <summary>
    /// Reads the named plural variants without allowing duplicate categories.
    /// </summary>
    /// <param name="element">The plural entry containing the variants.</param>
    /// <returns>The parsed variants indexed by grammatical category.</returns>
    private static Dictionary<LocalizationPluralCase, string?> ReadPluralForms(XElement element)
    {
        RejectMixedContent(element);
        var forms = new Dictionary<LocalizationPluralCase, string?>();
        foreach (XElement form in element.Elements())
        {
            LocalizationPluralCase category = form.Name.ToString() switch
            {
                "zero" => LocalizationPluralCase.Zero,
                "one" => LocalizationPluralCase.One,
                "two" => LocalizationPluralCase.Two,
                "few" => LocalizationPluralCase.Few,
                "many" => LocalizationPluralCase.Many,
                "other" => LocalizationPluralCase.Other,
                _ => throw new InvalidDataException($"Unknown plural form '{form.Name}'.")
            };

            if (!forms.TryAdd(category, ReadText(form)))
                throw new InvalidDataException($"Duplicate plural form '{form.Name}'.");
        }

        if (forms.Count == 0)
            throw new InvalidDataException("A plural entry must contain at least one form.");

        return forms;
    }

    /// <summary>
    /// Reads the text of a leaf element without interpreting markup.
    /// </summary>
    /// <param name="element">The element containing a translation.</param>
    /// <returns>The untrimmed translation text.</returns>
    private static string ReadText(XElement element)
    {
        if (element.HasElements)
            throw new InvalidDataException($"Unexpected nested element in '{element.Name}'.");

        return element.Value;
    }

    /// <summary>
    /// Rejects stray text in an element that should only contain child elements.
    /// </summary>
    /// <param name="element">The element to validate.</param>
    private static void RejectMixedContent(XElement element)
    {
        foreach (var node in element.Nodes())
        {
            if (node is XText text && !string.IsNullOrWhiteSpace(text.Value))
                throw new InvalidDataException($"Unexpected text in '{element.Name}'.");
        }
    }

    private static LocalizationPluralCase ResolvePluralCase(
        IReadOnlyDictionary<LocalizationPluralCase, string?> pluralCases,
        int quantity)
    {
        return quantity switch
        {
            0 when pluralCases.ContainsKey(LocalizationPluralCase.Zero) =>
                LocalizationPluralCase.Zero,
            1 when pluralCases.ContainsKey(LocalizationPluralCase.One) =>
                LocalizationPluralCase.One,
            2 when pluralCases.ContainsKey(LocalizationPluralCase.Two) =>
                LocalizationPluralCase.Two,
            >= 3 and <= 4 when pluralCases.ContainsKey(LocalizationPluralCase.Few) =>
                LocalizationPluralCase.Few,
            >= 5 when pluralCases.ContainsKey(LocalizationPluralCase.Many) =>
                LocalizationPluralCase.Many,
            _ => LocalizationPluralCase.Default
        };
    }
}
