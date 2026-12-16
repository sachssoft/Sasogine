using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace Sachssoft.Engine.Graphics.Text;

/// <summary>Measures and draws a dynamically rasterized, cached FontStashSharp font variant.</summary>
/// <param name="face">The immutable source font face.</param>
/// <param name="size">The logical font size.</param>
/// <param name="mode">The requested rendering mode.</param>
internal sealed class FontStashFont(FontFace face, float size, FontRenderingMode mode) : IFont
{
    /// <summary>The fixed number of cached text measurements.</summary>
    private const int CacheSize = 256;

    /// <summary>The longest string eligible for the measurement cache.</summary>
    private const int MaximumCachedLength = 128;

    /// <summary>Stores reusable measurements for this exact size and rendering mode.</summary>
    private (string? Text, Size2 Size)[]? _measurements;

    /// <summary>References the shared measurement system with matching rasterization settings.</summary>
    private FontSystem? _measurementSystem;

    /// <inheritdoc/>
    public FontFace Face => face;

    /// <inheritdoc/>
    public float Size => size;

    /// <inheritdoc/>
    public bool CanDrawGlyphs => true;

    /// <inheritdoc/>
    public bool HasInkBounds => true;

    /// <inheritdoc/>
    public FontRenderingMode RenderingMode => mode;

    /// <summary>Returns the cached variant for a different rendering mode.</summary>
    /// <param name="renderingMode">The requested rendering mode.</param>
    /// <returns>The borrowed cached font variant.</returns>
    public IFont WithRenderingMode(FontRenderingMode renderingMode) =>
        mode == renderingMode ? this : face.GetFont(size, renderingMode);

    /// <inheritdoc/>
    public Size2 Measure(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var system = _measurementSystem ??= FontStashSharpBackend.GetMeasurementSystem(face, mode);
        lock (system)
        {
            if (text.Length == 0 || text.Length > MaximumCachedLength)
                return new Size2(system.GetFont(size).MeasureString(text));
            var measurements = _measurements ??= new (string?, Size2)[CacheSize];
            ref var entry = ref measurements[text.GetHashCode(StringComparison.Ordinal) & (CacheSize - 1)];
            if (string.Equals(entry.Text, text, StringComparison.Ordinal))
                return entry.Size;
            Size2 measured = new(system.GetFont(size).MeasureString(text));
            entry = (text, measured);
            return measured;
        }
    }

    /// <inheritdoc/>
    public Bounds2 MeasureInkBounds(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (text.Length == 0)
            return Bounds2.Zero;
        var system = _measurementSystem ??= FontStashSharpBackend.GetMeasurementSystem(face, mode);
        lock (system)
        {
            var bounds = system.GetFont(size).TextBounds(text, Vector2.Zero);
            return new Bounds2(bounds.X, bounds.Y, bounds.X2 - bounds.X, bounds.Y2 - bounds.Y);
        }
    }

    /// <inheritdoc/>
    public void Draw(SpriteBatch batch, string text, Vector2 position, Color color) =>
        Draw(batch, text, position, color, null);

    /// <inheritdoc/>
    public void Draw(SpriteBatch batch, string text, Vector2 position, Color color, CharacterLayoutOptions? layout)
    {
        ArgumentNullException.ThrowIfNull(batch);
        FontStashSharpBackend.GetRenderFont(batch.GraphicsDevice, face, size, mode).DrawText(batch, text, position, color,
            characterSpacing: layout?.CharacterSpacing ?? 0f, lineSpacing: layout?.LineSpacing ?? 0f);
    }

    /// <inheritdoc/>
    public void DrawGlyphs(IFontGlyphSink sink, string text, TextTransform transform, Color color,
        CharacterLayoutOptions? layout = null)
    {
        ArgumentNullException.ThrowIfNull(sink);
        FontStashSharpBackend.GetRenderFont(sink.GraphicsDevice, face, size, mode).DrawText(FontStashGlyphRenderer.Get(sink),
            text, new Vector2(transform.Position.X, transform.Position.Y), color, rotation: transform.Rotation,
            origin: new Vector2(transform.Pivot.X, transform.Pivot.Y), scale: transform.Scale,
            characterSpacing: layout?.CharacterSpacing ?? 0f, lineSpacing: layout?.LineSpacing ?? 0f);
    }
}
