using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine.Graphics.Cameras;
using Sachssoft.Engine.Graphics.Text;
using System;

namespace Sachssoft.Engine.Graphics.Rendering.Batches
{
    /// <summary>
    /// Provides batched text rendering through the Sasogine rendering pipeline.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Fonts are resolved through a shared <see cref="FontRegistry"/> and
    /// rasterized through the configured FontStashSharp backend.
    /// </para>
    /// <para>
    /// Generated glyphs are submitted to a <see cref="MultiFrameBatch"/> and
    /// therefore use the same shader and camera pipeline as other Sasogine
    /// rendering batches.
    /// </para>
    /// </remarks>
    public sealed class FontBatch : IDisposable
    {
        /// <summary>Forwards generated glyphs to the frame batch.</summary>
        private readonly FontBatchRenderer _fontRenderer;

        /// <summary>Resolves and rasterizes fonts for the batch.</summary>
        private readonly IFontBackend _fontBackend;

        /// <summary>Collects and renders glyph quads across atlas pages.</summary>
        private readonly MultiFrameBatch _frameBatch;

        /// <summary>Whether the batch has been disposed.</summary>
        private bool _disposed;

        /// <summary>Whether the batch is accepting text submissions.</summary>
        private bool _isDrawing;

        /// <summary>
        /// Initializes a new instance of the <see cref="FontBatch"/> class.
        /// </summary>
        /// <param name="graphicsDevice">
        /// The graphics device used for font rendering.
        /// </param>
        /// <param name="fontRegistry">
        /// The registry containing the fonts available to the batch.
        /// </param>
        /// <param name="fontBackend">An optional caller-owned backend that receives the registered families.</param>
        public FontBatch(
            GraphicsDevice graphicsDevice,
            FontRegistry fontRegistry, IFontBackend? fontBackend = null)
        {
            ArgumentNullException.ThrowIfNull(graphicsDevice);
            ArgumentNullException.ThrowIfNull(fontRegistry);

            FontRegistry = fontRegistry;

            _frameBatch = new MultiFrameBatch(graphicsDevice);
            _fontBackend = fontBackend ?? new FontStashSharpBackend(fontRegistry);
            _fontRenderer = new FontBatchRenderer(graphicsDevice, _frameBatch);

            if (fontBackend is not null)
                FontRegistry.RegisterTo(fontBackend);
        }

        /// <summary>
        /// Gets the font registry associated with the batch.
        /// </summary>
        public FontRegistry FontRegistry
        {
            get;
        }

        /// <summary>
        /// Gets the font backend used by the batch.
        /// </summary>
        public IFontBackend FontBackend => _fontBackend;

        /// <summary>
        /// Begins text rendering using the specified shader and camera.
        /// </summary>
        /// <param name="shader">
        /// The shader used to render glyphs.
        /// </param>
        /// <param name="camera">
        /// The camera used to transform rendered text.
        /// </param>
        public void Begin(IShader shader, ICamera camera)
        {
            Begin(shader, camera, DrawBatchMode.Deferred);
        }

        /// <summary>Begins text rendering with the specified batching and ordering mode.</summary>
        /// <param name="shader">The shader used to render glyphs.</param>
        /// <param name="camera">The camera used to transform rendered text.</param>
        /// <param name="batchMode">Ordering mode; defaults to the existing texture grouping.</param>
        public void Begin(IShader shader, ICamera camera, DrawBatchMode batchMode = DrawBatchMode.Deferred)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(shader);
            ArgumentNullException.ThrowIfNull(camera);

            if (_isDrawing)
                throw new InvalidOperationException("The font batch has already begun.");

            _frameBatch.Begin(shader, camera, batchMode);
            _isDrawing = true;
        }

        /// <summary>
        /// Adds text using the specified font options.
        /// </summary>
        /// <param name="text">
        /// The text to add.
        /// </param>
        /// <param name="font">
        /// The font options used to resolve the font.
        /// </param>
        /// <param name="transform">
        /// The local transformation applied to the text.
        /// </param>
        /// <param name="color">
        /// The text color.
        /// </param>
        /// <param name="layout">
        /// Optional character and line spacing options.
        /// </param>
        public void AddText(
            string text,
            FontOptions font,
            TextTransform transform,
            Color color,
            CharacterLayoutOptions? layout)
        {
            AddText(text, font, transform, color, layout, 0f);
        }

        /// <summary>Adds text using font options and the specified sorting depth.</summary>
        /// <param name="text">The text to add.</param>
        /// <param name="font">The font options used to resolve the font.</param>
        /// <param name="transform">The local transformation applied to the text.</param>
        /// <param name="color">The text color.</param>
        /// <param name="layout">Optional character and line spacing options.</param>
        /// <param name="layerDepth">Finite sorting depth shared by all glyphs in the text; larger values are farther back.</param>
        /// <exception cref="ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
        public void AddText(string text, FontOptions font, TextTransform transform, Color color,
            CharacterLayoutOptions? layout = null, float layerDepth = 0f)
        {
            CheckBegin();

            ArgumentNullException.ThrowIfNull(text);
            ArgumentNullException.ThrowIfNull(font);

            if (!float.IsFinite(layerDepth))
                throw new ArgumentOutOfRangeException(nameof(layerDepth));

            float previousDepth = _fontRenderer.LayerDepth;
            _fontRenderer.LayerDepth = layerDepth;

            try
            {
                _fontBackend.GetFont(font.FontName, font.Size, font.Weight, font.Style)
                    .DrawGlyphs(_fontRenderer, text, transform, color, layout);
            }
            finally
            {
                _fontRenderer.LayerDepth = previousDepth;
            }
        }

        /// <summary>
        /// Adds text using the specified registered font family.
        /// </summary>
        /// <param name="text">The text to add.</param>
        /// <param name="fontName">The registered font family name.</param>
        /// <param name="size">Font size used to rasterize the text.</param>
        /// <param name="transform">The local transformation applied to the text.</param>
        /// <param name="color">The text color.</param>
        /// <param name="layout">Optional character and line spacing options.</param>
        public void AddText(
            string text,
            string fontName,
            int size,
            TextTransform transform,
            Color color,
            CharacterLayoutOptions? layout)
        {
            AddText(text, fontName, size, transform, color, layout, 0f);
        }

        /// <summary>Adds text using a font family and the specified sorting depth.</summary>
        /// <param name="text">The text to add.</param>
        /// <param name="fontName">The registered font family name.</param>
        /// <param name="size">Font size used to rasterize the text.</param>
        /// <param name="transform">The local transformation applied to the text.</param>
        /// <param name="color">The text color.</param>
        /// <param name="layout">Optional character and line spacing options.</param>
        /// <param name="layerDepth">Finite sorting depth shared by all glyphs in the text; larger values are farther back.</param>
        /// <exception cref="ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
        public void AddText(string text, string fontName, int size, TextTransform transform, Color color,
            CharacterLayoutOptions? layout = null, float layerDepth = 0f)
        {
            AddText(
                text,
                new FontOptions(
                    fontName,
                    size: size),
                transform,
                color,
                layout,
                layerDepth);
        }

        /// <summary>
        /// Adds text using the specified font face.
        /// </summary>
        /// <param name="text">The text to add.</param>
        /// <param name="fontFace">The registered font face used to render the text.</param>
        /// <param name="size">Font size used to rasterize the text.</param>
        /// <param name="transform">The local transformation applied to the text.</param>
        /// <param name="color">The text color.</param>
        /// <param name="layout">Optional character and line spacing options.</param>
        public void AddText(
            string text,
            FontFace fontFace,
            int size,
            TextTransform transform,
            Color color,
            CharacterLayoutOptions? layout)
        {
            AddText(text, fontFace, size, transform, color, layout, 0f);
        }

        /// <summary>Adds text using a font face and the specified sorting depth.</summary>
        /// <param name="text">The text to add.</param>
        /// <param name="fontFace">The registered font face used to render the text.</param>
        /// <param name="size">Font size used to rasterize the text.</param>
        /// <param name="transform">The local transformation applied to the text.</param>
        /// <param name="color">The text color.</param>
        /// <param name="layout">Optional character and line spacing options.</param>
        /// <param name="layerDepth">Finite sorting depth shared by all glyphs in the text; larger values are farther back.</param>
        /// <exception cref="ArgumentOutOfRangeException">The sorting depth is not finite.</exception>
        public void AddText(string text, FontFace fontFace, int size, TextTransform transform, Color color,
            CharacterLayoutOptions? layout = null, float layerDepth = 0f)
        {
            CheckBegin();

            ArgumentNullException.ThrowIfNull(text);
            ArgumentNullException.ThrowIfNull(fontFace);

            if (size <= 0)
                throw new ArgumentOutOfRangeException(nameof(size));

            if (!float.IsFinite(layerDepth))
                throw new ArgumentOutOfRangeException(nameof(layerDepth));

            float previousDepth = _fontRenderer.LayerDepth;
            _fontRenderer.LayerDepth = layerDepth;

            try
            {
                _fontBackend.GetFont(fontFace, size).DrawGlyphs(_fontRenderer, text, transform, color, layout);
            }
            finally
            {
                _fontRenderer.LayerDepth = previousDepth;
            }
        }

        /// <summary>
        /// Ends text rendering.
        /// </summary>
        public void End()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (!_isDrawing)
                throw new InvalidOperationException("The font batch has not begun.");

            try
            {
                _frameBatch.End();
            }
            finally
            {
                _isDrawing = false;
            }
        }

        /// <summary>
        /// Releases resources used by the batch.
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
                return;

            _frameBatch.Dispose();

            _disposed = true;

            GC.SuppressFinalize(this);
        }

        /// <summary>Ensures the batch is active and has not been disposed.</summary>
        private void CheckBegin()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (!_isDrawing)
            {
                throw new InvalidOperationException(
                    "Begin must be called before adding text.");
            }
        }
    }
}
