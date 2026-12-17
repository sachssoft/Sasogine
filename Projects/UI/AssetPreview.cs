namespace Sachssoft.Engine.Controls;
/// <summary>
/// Describes a borrowed texture region. Its owner retains responsibility for disposal.
/// </summary>
public sealed class AssetPreview
{
    /// <summary>
    /// Creates a preview for a texture or atlas region.
    /// </summary>
    /// <param name="texture">The borrowed, available texture.</param>
    /// <param name="source">The optional crop in texture pixels.</param>
    /// <exception cref="ArgumentOutOfRangeException">The crop is empty or outside the texture.</exception>
    /// <exception cref="ObjectDisposedException">The texture has been disposed.</exception>
    public AssetPreview(Texture2D texture, Rectangle? source = null)
    {
        ArgumentNullException.ThrowIfNull(texture);
        ObjectDisposedException.ThrowIf(texture.IsDisposed, texture);
        Texture = texture;
        Source = source ?? texture.Bounds;
        if (Source.Width <= 0 || Source.Height <= 0 || Source.X < 0 || Source.Y < 0 ||
            (long)Source.X + Source.Width > texture.Width || (long)Source.Y + Source.Height > texture.Height)
            throw new ArgumentOutOfRangeException(nameof(source));
    }
    /// <summary>
    /// Gets the caller-owned texture.
    /// </summary>
    public Texture2D Texture { get; }
    /// <summary>
    /// Gets the texture region.
    /// </summary>
    public Rectangle Source { get; }
}
