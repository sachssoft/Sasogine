using Microsoft.Xna.Framework;
using Sachssoft.Engine.Controls.Brushes;
using Sachssoft.Engine;
using Sachssoft.Engine.Gameplay.Curves;
using Sachssoft.Engine.Graphics;
using Sachssoft.Engine.Graphics.Rendering;
using Sachssoft.Engine.Graphics.Text;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Sachssoft.Engine.Controls.Styling;
/// <summary>
/// Explicit named converters. Generic delegate registration is AOT-safe and requires no reflection.
/// </summary>
public sealed class ValueConverterRegistry
{
    private static bool InheritFont(string value) => Null(value) || value == "inherit";
    private static int ReadFontSize(string value)
    {
        int size = int.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture);
        return size > 0 ? size : throw new FormatException("FontSize must be positive.");
    }

    private static FontWeight ReadFontWeight(string value) => value switch
    {
        "Normal" or "Regular" or "400" => FontWeight.Normal,
        "Bold" or "700" => FontWeight.Bold,
        _ => throw new FormatException("Unknown font weight.")};
    private static FontStyle ReadFontStyle(string value) => value switch
    {
        "Normal" or "Regular" => FontStyle.Normal,
        "Italic" => FontStyle.Italic,
        _ => throw new FormatException("Unknown font style.")};
    private int _revision;
    internal int Revision => _revision;

    private readonly Dictionary<string, IStyleValueConverter> _converters = new(StringComparer.Ordinal);
    /// <summary>
    /// Creates the built-in explicit converters.
    /// </summary>
    public ValueConverterRegistry() : this(null)
    {
    }

    /// <summary>
    /// Creates the built-in converters with optional named brush resolution.
    /// </summary>
    /// <param name="brushes">The registry used to resolve named brushes.</param>
    public ValueConverterRegistry(BrushRegistry? brushes)
    {
        Register<ProgressBarMode>("ProgressBarMode", static text => text switch
        {
            "Determinate" => ProgressBarMode.Determinate,
            "Indeterminate" => ProgressBarMode.Indeterminate,
            _ => throw new FormatException("Unknown ProgressBarMode.")
        }, static value => value switch
        {
            ProgressBarMode.Determinate => "Determinate",
            ProgressBarMode.Indeterminate => "Indeterminate",
            _ => throw new FormatException("Unknown ProgressBarMode.")
        });
        Register<CarouselTransition>("CarouselTransition", static text => text switch
        {
            "None" => CarouselTransition.None,
            "Slide" => CarouselTransition.Slide,
            "Fade" => CarouselTransition.Fade,
            _ => throw new FormatException("Unknown CarouselTransition.")
        }, static value => value switch
        {
            CarouselTransition.None => "None",
            CarouselTransition.Slide => "Slide",
            CarouselTransition.Fade => "Fade",
            _ => throw new FormatException("Unknown CarouselTransition.")
        });
        Register<CarouselNavigationMode>("CarouselNavigationMode", static text =>
        {
            CarouselNavigationMode result = CarouselNavigationMode.None;
            foreach (string part in text.Split(new[] { ',', '|' }, StringSplitOptions.TrimEntries))
                result |= part switch
                {
                    "None" => CarouselNavigationMode.None,
                    "Arrows" => CarouselNavigationMode.Arrows,
                    "Swipe" => CarouselNavigationMode.Swipe,
                    "Keyboard" => CarouselNavigationMode.Keyboard,
                    "All" => CarouselNavigationMode.All,
                    _ => throw new FormatException("Unknown carousel navigation mode.")
                };
            return result;
        }, static value =>
        {
            if ((value & ~CarouselNavigationMode.All) != 0) throw new FormatException("Unknown carousel navigation mode.");
            if (value == CarouselNavigationMode.None) return "None";
            if (value == CarouselNavigationMode.All) return "All";
            return ((value & CarouselNavigationMode.Arrows) != 0 ? "Arrows" : "") +
                ((value & CarouselNavigationMode.Swipe) != 0 ? ((value & CarouselNavigationMode.Arrows) != 0 ? ", Swipe" : "Swipe") : "") +
                ((value & CarouselNavigationMode.Keyboard) != 0 ? ((value & (CarouselNavigationMode.Arrows | CarouselNavigationMode.Swipe)) != 0 ? ", Keyboard" : "Keyboard") : "");
        });
        Register<Placement>("Placement", static text => text switch
        {
            "Left" => Placement.Left,
            "Right" => Placement.Right,
            "Top" => Placement.Top,
            "Bottom" => Placement.Bottom,
            _ => throw new FormatException("Unknown icon placement.")
        }, static value => value switch
        {
            Placement.Left => "Left",
            Placement.Right => "Right",
            Placement.Top => "Top",
            Placement.Bottom => "Bottom",
            _ => throw new FormatException("Unknown icon placement.")
        });
        Register<SizeToContent>("SizeToContent", static text => text switch
        {
            "Manual" => SizeToContent.Manual,
            "Width" => SizeToContent.Width,
            "Height" => SizeToContent.Height,
            "WidthAndHeight" => SizeToContent.WidthAndHeight,
            _ => throw new FormatException("Unknown SizeToContent.")
        }, static value => value switch
        {
            SizeToContent.Manual => "Manual",
            SizeToContent.Width => "Width",
            SizeToContent.Height => "Height",
            SizeToContent.WidthAndHeight => "WidthAndHeight",
            _ => throw new FormatException("Unknown SizeToContent.")
        });
        Register<CloseButtonPlacement>("CloseButtonPlacement", static text => text switch
        {
            "Left" => CloseButtonPlacement.Left,
            "Right" => CloseButtonPlacement.Right,
            _ => throw new FormatException("Unknown CloseButtonPlacement.")
        }, static value => value switch
        {
            CloseButtonPlacement.Left => "Left",
            CloseButtonPlacement.Right => "Right",
            _ => throw new FormatException("Unknown CloseButtonPlacement.")
        });

        Register<string?>("NullableFontName", static s => InheritFont(s) ? null : string.IsNullOrWhiteSpace(s) ? throw new FormatException("FontName must not be blank.") : s.Trim(), static s => s ?? "null");
        Register<FontRenderingMode?>("NullableFontRenderingMode", static s => InheritFont(s) ? null : s switch
        {
            "Default" => FontRenderingMode.Default,
            "Pixel" => FontRenderingMode.Pixel,
            "Smooth" => FontRenderingMode.Smooth,
            "Precise" => FontRenderingMode.Precise,
            _ => throw new FormatException("Unknown font rendering mode.")
        }, static mode => mode switch
        {
            null => "null",
            FontRenderingMode.Default => "Default",
            FontRenderingMode.Pixel => "Pixel",
            FontRenderingMode.Smooth => "Smooth",
            FontRenderingMode.Precise => "Precise",
            _ => throw new FormatException("Unknown font rendering mode.")
        });
        Register<int?>("NullableFontSize", static s => InheritFont(s) ? null : ReadFontSize(s), static v => v?.ToString(CultureInfo.InvariantCulture) ?? "null");
        Register<FontWeight>("FontWeight", ReadFontWeight, static v => v switch
        {
            FontWeight.Normal => "Normal",
            FontWeight.Bold => "Bold",
            _ => throw new FormatException("Unknown font weight.")});
        Register<FontStyle>("FontStyle", ReadFontStyle, static v => v switch
        {
            FontStyle.Normal => "Normal",
            FontStyle.Italic => "Italic",
            _ => throw new FormatException("Unknown font style.")});
        Register<FontWeight?>("NullableFontWeight", static s => InheritFont(s) ? null : ReadFontWeight(s), static v => v is null ? "null" : v == FontWeight.Bold ? "Bold" : "Normal");
        Register<FontStyle?>("NullableFontStyle", static s => InheritFont(s) ? null : ReadFontStyle(s), static v => v is null ? "null" : v == FontStyle.Italic ? "Italic" : "Normal");
        Register<AssetViewMode>("AssetViewMode", static s => s switch
        {
            "Tiles" => AssetViewMode.Tiles,
            "List" => AssetViewMode.List,
            _ => throw new FormatException("Unknown AssetViewMode.")}, static v => v == AssetViewMode.Tiles ? "Tiles" : "List");
        Register<ChartKind>("ChartKind", static s => s switch
        {
            "Line" => ChartKind.Line,
            "Bar" => ChartKind.Bar,
            "Step" => ChartKind.Step,
            _ => throw new FormatException("Unknown ChartKind.")}, static v => v switch
        {
            ChartKind.Line => "Line",
            ChartKind.Bar => "Bar",
            ChartKind.Step => "Step",
            _ => throw new FormatException("Unknown ChartKind.")});
        Register<ScriptLanguage>("ScriptLanguage", static s => s switch
        {
            "PlainText" => ScriptLanguage.PlainText,
            "Lua" => ScriptLanguage.Lua,
            "Python" => ScriptLanguage.Python,
            "CSharp" => ScriptLanguage.CSharp,
            _ => throw new FormatException("Unknown ScriptLanguage.")}, static v => v switch
        {
            ScriptLanguage.PlainText => "PlainText",
            ScriptLanguage.Lua => "Lua",
            ScriptLanguage.Python => "Python",
            ScriptLanguage.CSharp => "CSharp",
            _ => throw new FormatException("Unknown ScriptLanguage.")});
        Register<CurveInterpolation?>("NullableCurveInterpolation", static s => s switch
        {
            "null" => null,
            "Step" => CurveInterpolation.Step,
            "Linear" => CurveInterpolation.Linear,
            "Monotone" => CurveInterpolation.Monotone,
            _ => throw new FormatException("Unknown curve interpolation.")}, static v => v switch
        {
            null => "null",
            CurveInterpolation.Step => "Step",
            CurveInterpolation.Linear => "Linear",
            CurveInterpolation.Monotone => "Monotone",
            _ => throw new FormatException("Unknown curve interpolation.")});
        Register<decimal>("Decimal", static s => decimal.Parse(s, NumberStyles.Number | NumberStyles.AllowExponent, CultureInfo.InvariantCulture), static v => v.ToString(CultureInfo.InvariantCulture));
        Register<Control?>("Control", static s => Null(s) ? null : throw new KeyNotFoundException("Register a Control converter for named content."), static v => v is null ? "null" : throw new NotSupportedException("Provide a content ID or typed control."));
        Register<DateOnly>("Date", static s => DateOnly.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture), static d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        Register<DateOnly?>("NullableDate", static s => Null(s) ? null : DateOnly.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture), static d => d?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "null");
        Register<TimeOnly>("Time", static s => ParseTime(s), static t => t.ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture));
        Register<TimeOnly?>("NullableTime", static s => Null(s) ? null : ParseTime(s), static t => t?.ToString("HH:mm:ss.fffffff", CultureInfo.InvariantCulture) ?? "null");
        Register<DayOfWeek>("DayOfWeek", static s => s switch
        {
            "Sunday" => DayOfWeek.Sunday,
            "Monday" => DayOfWeek.Monday,
            "Tuesday" => DayOfWeek.Tuesday,
            "Wednesday" => DayOfWeek.Wednesday,
            "Thursday" => DayOfWeek.Thursday,
            "Friday" => DayOfWeek.Friday,
            "Saturday" => DayOfWeek.Saturday,
            _ => throw new FormatException("Unknown weekday.")}, static d => d switch
        {
            DayOfWeek.Sunday => "Sunday",
            DayOfWeek.Monday => "Monday",
            DayOfWeek.Tuesday => "Tuesday",
            DayOfWeek.Wednesday => "Wednesday",
            DayOfWeek.Thursday => "Thursday",
            DayOfWeek.Friday => "Friday",
            DayOfWeek.Saturday => "Saturday",
            _ => throw new FormatException("Unknown weekday.")});
        Register<JoystickMovementMode>("JoystickMovementMode", static s => s switch
        {
            "Free" => JoystickMovementMode.Free,
            "Horizontal" => JoystickMovementMode.Horizontal,
            "Vertical" => JoystickMovementMode.Vertical,
            "CustomAxis" => JoystickMovementMode.CustomAxis,
            _ => throw InvalidEnum(s)}, static v => v switch
        {
            JoystickMovementMode.Free => "Free",
            JoystickMovementMode.Horizontal => "Horizontal",
            JoystickMovementMode.Vertical => "Vertical",
            JoystickMovementMode.CustomAxis => "CustomAxis",
            _ => throw InvalidEnum("JoystickMovementMode")});
        Register<JoystickPlacementMode>("JoystickPlacementMode", static s => s switch
        {
            "Fixed" => JoystickPlacementMode.Fixed,
            "Floating" => JoystickPlacementMode.Floating,
            _ => throw InvalidEnum(s)}, static v => v switch
        {
            JoystickPlacementMode.Fixed => "Fixed",
            JoystickPlacementMode.Floating => "Floating",
            _ => throw InvalidEnum("JoystickPlacementMode")});
        Register<Vector2>("Vector2", static s =>
        {
            float[] a = Numbers(s);
            return a.Length == 2 ? new Vector2(a[0], a[1]) : throw new FormatException("Vector requires two numbers.");
        }, static v => Join(v.X, v.Y));
        Register<CurveBase?>("Curve", static s => s switch
        {
            "null" => null,
            "Linear" => new LinearCurve(),
            "QuadraticIn" => new QuadraticInCurve(),
            "CubicIn" => new CubicInCurve(),
            "SineInOut" => new SineInOutCurve(),
            _ => throw new KeyNotFoundException("Register a Curve converter for application curve IDs.")}, static c => c switch
        {
            null => "null",
            LinearCurve => "Linear",
            QuadraticInCurve => "QuadraticIn",
            CubicInCurve => "CubicIn",
            SineInOutCurve => "SineInOut",
            _ => throw new NotSupportedException("Use a named curve ID in a style.")});
        Register<System.Windows.Input.ICommand?>("Command", static text => Null(text) ? null : throw new KeyNotFoundException("Register a Command converter for named application commands."), static command => command is null ? "null" : throw new NotSupportedException("Use a named command ID in a style."));
        Register<object?>("CommandParameter", static text => text == "null" ? null : text, static value => value is null ? "null" : value is string text ? text : throw new NotSupportedException("Provide object command parameters in the typed definition."));
        Register<ColorPickerModel>("ColorPickerModel", static value => value switch
        {
            "Rgba" => ColorPickerModel.Rgba,
            "Rgb" => ColorPickerModel.Rgb,
            "NormalizedRgb" => ColorPickerModel.NormalizedRgb,
            "Hsl" => ColorPickerModel.Hsl,
            "Hsv" => ColorPickerModel.Hsv,
            "LinearRgb" => ColorPickerModel.LinearRgb,
            "Oklab" => ColorPickerModel.Oklab,
            _ => throw new FormatException("Unknown color model.")}, static value => value switch
        {
            ColorPickerModel.Rgba => "Rgba",
            ColorPickerModel.Rgb => "Rgb",
            ColorPickerModel.NormalizedRgb => "NormalizedRgb",
            ColorPickerModel.Hsl => "Hsl",
            ColorPickerModel.Hsv => "Hsv",
            ColorPickerModel.LinearRgb => "LinearRgb",
            ColorPickerModel.Oklab => "Oklab",
            _ => throw new FormatException("Unknown color model.")});
        Register("GridLength", GridLength.Parse, static value => value.ToString());
        Register("String", static s => s, static s => s);
        Register("Boolean", static s => bool.Parse(s), static v => v ? "true" : "false");
        Register<bool?>("NullableBoolean", static s => Null(s) ? null : bool.Parse(s), static v => v.HasValue ? (v.Value ? "true" : "false") : "null");
        Register("Int32", static s => int.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture), static v => v.ToString(CultureInfo.InvariantCulture));
        Register("Single", Number, static v => v.ToString("R", CultureInfo.InvariantCulture));
        Register<float?>("NullableSingle", static s => Null(s) ? null : Number(s), static v => v?.ToString("R", CultureInfo.InvariantCulture) ?? "null");
        Register("Insets2", static s =>
        {
            float[] a = Numbers(s);
            return a.Length switch
            {
                1 => new Insets2(a[0]),
                2 => new Insets2(a[0], a[1]),
                4 => new Insets2(a[0], a[1], a[2], a[3]),
                _ => throw new FormatException("Insets require one, two or four numbers.")};
        }, static v => Join(v.Left, v.Top, v.Right, v.Bottom));
        Register("Size2", static s =>
        {
            float[] a = Numbers(s);
            return a.Length switch
            {
                1 => new Size2(a[0]),
                2 => new Size2(a[0], a[1]),
                _ => throw new FormatException("Size requires one or two numbers.")};
        }, static v => Join(v.Width, v.Height));
        Register<Vector2?>("NullableVector2", static s =>
        {
            if (Null(s))
                return null;
            float[] a = Numbers(s);
            return a.Length == 2 ? new Vector2(a[0], a[1]) : throw new FormatException("Vector requires two numbers.");
        }, static v => v.HasValue ? Join(v.Value.X, v.Value.Y) : "null");
        Register("Color", ParseColor, static v => $"{v.R},{v.G},{v.B},{v.A}");
        Register<Brush>("Brush", text => ParseBrush(text, brushes), brush => FormatBrush(brush, brushes));
        Register<LayoutAlignment>("LayoutAlignment", static s => s switch
        {
            "Start" => LayoutAlignment.Start,
            "Center" => LayoutAlignment.Center,
            "End" => LayoutAlignment.End,
            "Stretch" => LayoutAlignment.Stretch,
            _ => throw InvalidEnum(s)}, static v => v switch
        {
            LayoutAlignment.Start => "Start",
            LayoutAlignment.Center => "Center",
            LayoutAlignment.End => "End",
            LayoutAlignment.Stretch => "Stretch",
            _ => throw InvalidEnum("LayoutAlignment")});
        Register<Orientation>("Orientation", static s => s switch
        {
            "Horizontal" => Orientation.Horizontal,
            "Vertical" => Orientation.Vertical,
            _ => throw InvalidEnum(s)}, static v => v == Orientation.Horizontal ? "Horizontal" : v == Orientation.Vertical ? "Vertical" : throw InvalidEnum("Orientation"));
        Register<ScrollBarVisibility>("ScrollBarVisibility", static s => s switch
        {
            "Auto" => ScrollBarVisibility.Auto,
            "Always" => ScrollBarVisibility.Always,
            "Hidden" => ScrollBarVisibility.Hidden,
            _ => throw InvalidEnum(s)}, static v => v switch
        {
            ScrollBarVisibility.Auto => "Auto",
            ScrollBarVisibility.Always => "Always",
            ScrollBarVisibility.Hidden => "Hidden",
            _ => throw InvalidEnum("ScrollBarVisibility")});
        Register<IFont?>("Font", static s => Null(s) ? null : throw new KeyNotFoundException("Register the Font converter for named application fonts."), static v => v is null ? "null" : throw new NotSupportedException("Use a named font ID in the style."));
        Register<TextureAlphaMode>(nameof(TextureAlphaMode), static value => value switch
        {
            nameof(TextureAlphaMode.Premultiplied) => TextureAlphaMode.Premultiplied,
            nameof(TextureAlphaMode.Straight) => TextureAlphaMode.Straight,
            _ => throw new FormatException("Unknown texture alpha mode.")
        }, static value => value switch
        {
            TextureAlphaMode.Premultiplied => nameof(TextureAlphaMode.Premultiplied),
            TextureAlphaMode.Straight => nameof(TextureAlphaMode.Straight),
            _ => throw new FormatException("Unknown texture alpha mode.")
        });
        Register<StretchMode>("StretchMode", static s => s switch
        {
            "None" => StretchMode.None,
            "Fill" => StretchMode.Fill,
            "Uniform" => StretchMode.Uniform,
            "UniformToFill" => StretchMode.UniformToFill,
            _ => throw InvalidEnum(s)}, static v => v switch
        {
            StretchMode.None => "None",
            StretchMode.Fill => "Fill",
            StretchMode.Uniform => "Uniform",
            StretchMode.UniformToFill => "UniformToFill",
            _ => throw InvalidEnum("StretchMode")});

        // Preserve named style converters while exposing the shared engine types.
        _converters["IconPlacement"] = _converters["Placement"];
        _converters["TabStripPlacement"] = _converters["Placement"];
        _converters["ControlAlignment"] = _converters["LayoutAlignment"];
        _converters["StackOrientation"] = _converters["Orientation"];
        _converters["ControlOrientation"] = _converters["Orientation"];
        _converters["ImageStretch"] = _converters["StretchMode"];
    }

    /// <summary>
    /// Registers or replaces one named converter. A formatter is optional.
    /// </summary>
    public void Register<T>(string id, Func<string, T> parse, Func<T, string>? format = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentNullException.ThrowIfNull(parse);
        _converters[id] = new StyleValueConverter<T>(parse, format);
        unchecked
        {
            _revision++;
        }
    }

    /// <summary>
    /// Converts through a compile-time-known delegate and validates the registered value type.
    /// </summary>
    public T Convert<T>(string id, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return _converters[id] is StyleValueConverter<T> converter ? converter.Parse(text) : throw new InvalidOperationException($"Converter '{id}' has a different registered value type.");
    }

    /// <summary>
    /// Resolves a textual or already typed style value through the registered converter.
    /// </summary>
    /// <typeparam name="T">The expected value type.</typeparam>
    /// <param name="id">The registered converter identifier.</param>
    /// <param name="value">The textual or typed style value.</param>
    /// <returns>The resolved value.</returns>
    /// <exception cref="ArgumentNullException">The value is null.</exception>
    /// <exception cref="InvalidOperationException">The converter or value has an incompatible type.</exception>
    public T Convert<T>(string id, object value)
    {
        ArgumentNullException.ThrowIfNull(value);

        if (value is string text)
            return Convert<T>(id, text);

        if (_converters[id] is not StyleValueConverter<T>)
            throw new InvalidOperationException($"Converter '{id}' has a different registered value type.");

        if (value is T typed)
            return typed;

        throw new InvalidOperationException($"Style value is incompatible with converter '{id}'.");
    }

    /// <summary>
    /// Formats a typed value through an explicitly registered formatter.
    /// </summary>
    public string Format<T>(string id, T value) => _converters[id] is StyleValueConverter<T> converter ? converter.Format(value) : throw new InvalidOperationException($"Converter '{id}' has a different registered value type.");
    private static bool Null(string s) => s.Length == 0 || s == "null";
    private static FormatException InvalidEnum(string s) => new($"Unknown enum value '{s}'.");
    private static float Number(string s)
    {
        float v = float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
        return float.IsFinite(v) ? v : throw new FormatException("Expected a finite number.");
    }

    private static float[] Numbers(string s)
    {
        string[] parts = s.Split(',');
        var a = new float[parts.Length];
        for (int i = 0; i < a.Length; i++)
            a[i] = Number(parts[i]);
        return a;
    }

    private static string Join(params float[] values)
    {
        var parts = new string[values.Length];
        for (int i = 0; i < parts.Length; i++)
            parts[i] = values[i].ToString("R", CultureInfo.InvariantCulture);
        return string.Join(",", parts);
    }

    /// <summary>Parses an invariant time of day with optional seconds and fractional precision.</summary>
    /// <param name="text">The serialized time value.</param>
    /// <returns>The exact time of day.</returns>
    private static TimeOnly ParseTime(string text) => TimeOnly.ParseExact(text,
        new[] { "HH:mm", "HH:mm:ss", "HH:mm:ss.fffffff", "HH:mm:ss.FFFFFFF" }, CultureInfo.InvariantCulture, DateTimeStyles.None);

    /// <summary>Parses a solid color or a named brush reference.</summary>
    /// <param name="text">The serialized brush value.</param>
    /// <param name="brushes">The optional named brush registry.</param>
    /// <returns>The resolved brush.</returns>
    /// <exception cref="FormatException">The resource kind is unsupported.</exception>
    /// <exception cref="KeyNotFoundException">The named brush cannot be resolved.</exception>
    private static Brush ParseBrush(string text, BrushRegistry? brushes)
    {
        if (!ResourceReference.TryParse(text, out string kind, out string name))
            return ParseColor(text).ToBrush();

        if (kind != "Brush")
            throw new FormatException($"Unsupported brush reference '{kind}'.");

        if (brushes is not null && brushes.TryGet(name, out Brush? brush))
            return brush;

        throw new KeyNotFoundException($"Unknown brush '{name}'.");
    }

    /// <summary>Formats a registered brush reference or an exact color literal.</summary>
    /// <param name="brush">The brush to format.</param>
    /// <param name="brushes">The optional brush resource registry.</param>
    /// <returns>The serialized brush value.</returns>
    /// <exception cref="NotSupportedException">The brush requires a resource reference.</exception>
    private static string FormatBrush(Brush brush, BrushRegistry? brushes)
    {
        if (brushes is not null)
        {
            foreach (string key in brushes.Keys)
            {
                if (brushes.TryGet(key, out Brush? registered) && ReferenceEquals(brush, registered))
                    return ResourceReference.Format("Brush", key);
            }
        }

        if (brush is SolidColorBrush solid && solid.Opacity == 1f)
        {
            Color color = solid.Color;
            return $"{color.R},{color.G},{color.B},{color.A}";
        }

        throw new NotSupportedException("Use a named brush reference in the style.");
    }

    private static Color ParseColor(string s)
    {
        if (s == "Transparent")
            return Color.Transparent;
        if (!s.Contains(','))
            return ControlSkin.ParseColor(s);
        string[] p = s.Split(',');
        if (p.Length is not (3 or 4))
            throw new FormatException("Color requires RGB or RGBA.");
        byte B(int i) => byte.Parse(p[i], NumberStyles.Integer, CultureInfo.InvariantCulture);
        return new Color(B(0), B(1), B(2), p.Length == 4 ? B(3) : (byte)255);
    }
}
