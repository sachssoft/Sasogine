namespace Sachssoft.Engine.Graphics.Paints;

/// <summary>Describes a contiguous index range rendered with the same paint state.</summary>
internal readonly struct PaintCommand
{
    /// <summary>Initializes a draw command for a contiguous index range.</summary>
    /// <param name="paint">The paint applied to the range.</param>
    /// <param name="startIndex">The first index of the range.</param>
    /// <param name="indexCount">The number of indices in the range.</param>
    public PaintCommand(ShapePaint paint, int startIndex, int indexCount)
    {
        Paint = paint;
        StartIndex = startIndex;
        IndexCount = indexCount;
    }

    /// <summary>Gets the paint applied to the range.</summary>
    public ShapePaint Paint
    {
        get;
    }

    /// <summary>Gets the first index of the range.</summary>
    public int StartIndex
    {
        get;
    }

    /// <summary>Gets the number of indices in the range.</summary>
    public int IndexCount
    {
        get;
    }
}
