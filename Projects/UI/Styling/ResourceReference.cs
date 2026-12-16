using System;

namespace Sachssoft.Engine.Controls.Styling;

/// <summary>Parses explicit, case-sensitive skin resource references without reflection.</summary>
internal static class ResourceReference
{
    /// <summary>Reads a typed resource reference or accepts an existing literal resource name.</summary>
    /// <param name="text">The literal name or braced reference.</param>
    /// <param name="expectedKind">The required reference kind.</param>
    /// <returns>The resource name.</returns>
    /// <exception cref="FormatException">The reference is malformed or has the wrong kind.</exception>
    internal static string Name(string text, string expectedKind)
    {
        if (!TryParse(text, out string kind, out string name))
            return text;

        if (kind != expectedKind)
            throw new FormatException($"Expected a {expectedKind} reference, not {kind}.");

        return name;
    }

    /// <summary>Parses a reference in the form {Kind Name}; ordinary literal values are not references.</summary>
    /// <param name="text">The serialized value.</param>
    /// <param name="kind">The resource kind, or an empty string for a literal.</param>
    /// <param name="name">The resource name, or an empty string for a literal.</param>
    /// <returns>Whether the value is a resource reference.</returns>
    /// <exception cref="FormatException">A braced reference is malformed.</exception>
    internal static bool TryParse(string text, out string kind, out string name)
    {
        ArgumentNullException.ThrowIfNull(text);
        kind = string.Empty;
        name = string.Empty;
        ReadOnlySpan<char> value = text.AsSpan().Trim();

        if (value.IsEmpty || value[0] != '{')
            return false;

        if (value.Length < 4 || value[^1] != '}')
            throw new FormatException($"Invalid resource reference '{text}'.");

        ReadOnlySpan<char> body = value[1..^1].Trim();
        int separator = body.IndexOfAny(' ', '\t');

        if (separator <= 0)
            throw new FormatException($"Invalid resource reference '{text}'.");

        ReadOnlySpan<char> resource = body[(separator + 1)..].Trim();

        if (resource.IsEmpty || body.IndexOfAny('{', '}') >= 0)
            throw new FormatException($"Invalid resource reference '{text}'.");

        kind = body[..separator].ToString();
        name = resource.ToString();
        return true;
    }

    /// <summary>Formats a resource kind and name using the canonical reference syntax.</summary>
    /// <param name="kind">The resource kind.</param>
    /// <param name="name">The resource name.</param>
    /// <returns>The formatted reference.</returns>
    internal static string Format(string kind, string name) => $"{{{kind} {name}}}";
}
