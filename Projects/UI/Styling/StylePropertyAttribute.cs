using System;

namespace Sachssoft.Engine.Controls.Styling;

/// <summary>
/// Supplies optional editor metadata for a style-backed property. The source generator reads
/// explicitly supplied values; the attribute does not change validation or style resolution.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class StylePropertyAttribute : Attribute
{
    /// <summary>Gets or sets the English editor label.</summary>
    public string? DisplayName
    {
        get;
        set;
    }

    /// <summary>Gets or sets the English editor description.</summary>
    public string? Description
    {
        get;
        set;
    }

    /// <summary>Gets or sets the English editor category.</summary>
    public string? Category
    {
        get;
        set;
    }

    /// <summary>Gets or sets the display order within the category.</summary>
    public int Order
    {
        get;
        set;
    }

    /// <summary>Gets or sets the suggested minimum editor value.</summary>
    public double Min
    {
        get;
        set;
    }

    /// <summary>Gets or sets the suggested maximum editor value.</summary>
    public double Max
    {
        get;
        set;
    }

    /// <summary>Gets or sets the suggested positive editing increment.</summary>
    public double Step
    {
        get;
        set;
    }

    /// <summary>Gets or sets the number of decimal places displayed by the editor.</summary>
    public int Precision
    {
        get;
        set;
    }

    /// <summary>Gets or sets the unit displayed beside the value.</summary>
    public string? Unit
    {
        get;
        set;
    }

    /// <summary>Gets or sets the editor display format.</summary>
    public string? Format
    {
        get;
        set;
    }

    /// <summary>Gets or sets an explicit editor identifier.</summary>
    public string? Editor
    {
        get;
        set;
    }

    /// <summary>Gets or sets an explicit metadata fallback value.</summary>
    public object? DefaultValue
    {
        get;
        set;
    }

    /// <summary>Gets or sets whether the property is visible in an inspector.</summary>
    public bool IsVisible
    {
        get;
        set;
    } = true;

    /// <summary>Gets or sets whether the editor must prevent editing.</summary>
    public bool IsReadOnly
    {
        get;
        set;
    }

    /// <summary>Gets or sets whether the property belongs to advanced settings.</summary>
    public bool IsAdvanced
    {
        get;
        set;
    }

    /// <summary>Gets or sets whether the editor offers a null value.</summary>
    public bool IsNullable
    {
        get;
        set;
    }
}
