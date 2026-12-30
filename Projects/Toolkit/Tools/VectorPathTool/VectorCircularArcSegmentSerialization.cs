using Sachssoft.Documents;
using Sachssoft.Documents.Serialization;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Provides serialization support for
/// <see cref="VectorCircularArcSegmentDefinition"/> instances.
/// </summary>
public sealed class VectorCircularArcSegmentSerialization :
    SerializationBase<VectorCircularArcSegmentDefinition>
{
    /// <summary>The serializer used for the arc's control nodes.</summary>
    private readonly VectorNodeSerialization _nodeSerialization;

    /// <summary>
    /// Initializes a new instance of the
    /// <see cref="VectorCircularArcSegmentSerialization"/> class.
    /// </summary>
    public VectorCircularArcSegmentSerialization()
    {
        _nodeSerialization = new VectorNodeSerialization();
    }

    /// <inheritdoc/>
    public override void Deserialize(
        VectorCircularArcSegmentDefinition target,
        FormatReaderBase reader)
    {
        target.CurveAxisX = reader.ReadPoint2(nameof(VectorCircularArcSegmentDefinition.CurveAxisX), new Point2(1f, 0f));
        target.CurveAxisY = reader.ReadPoint2(nameof(VectorCircularArcSegmentDefinition.CurveAxisY), new Point2(0f, 1f));
        VectorArcGeometry.SetCurveTransform(target, VectorArcGeometry.GetCurveTransform(target));

        if (reader.Contains(
            nameof(VectorCircularArcSegmentDefinition.ControlNode)))
        {
            var nodeReader = reader.Read(
                nameof(VectorCircularArcSegmentDefinition.ControlNode));

            _nodeSerialization.Deserialize(
                target.ControlNode,
                nodeReader!);
        }
    }

    /// <inheritdoc/>
    public override void Serialize(
        VectorCircularArcSegmentDefinition source,
        FormatWriterBase writer)
    {
        if (source.CurveAxisX != new Point2(1f, 0f) || source.CurveAxisY != new Point2(0f, 1f))
        {
            writer.WritePoint2(nameof(VectorCircularArcSegmentDefinition.CurveAxisX), source.CurveAxisX);
            writer.WritePoint2(nameof(VectorCircularArcSegmentDefinition.CurveAxisY), source.CurveAxisY);
        }

        var nodeWriter = writer.CreateWriter();

        _nodeSerialization.Serialize(
            source.ControlNode,
            nodeWriter);

        writer.Write(
            nameof(VectorCircularArcSegmentDefinition.ControlNode),
            nodeWriter);
    }
}