using Sachssoft.Documents;
using Sachssoft.Documents.Serialization;

namespace Sachssoft.Engine.Components.Tools;

/// <summary>
/// Provides serialization support for <see cref="VectorArcSegmentDefinition"/> instances.
/// </summary>
public sealed class VectorArcSegmentSerialization : SerializationBase<VectorArcSegmentDefinition>
{
    /// <summary>The serializer used for the arc's control nodes.</summary>
    private readonly VectorNodeSerialization _nodeSerialization;

    /// <summary>
    /// Initializes a new instance of the <see cref="VectorArcSegmentSerialization"/> class.
    /// </summary>
    public VectorArcSegmentSerialization()
    {
        _nodeSerialization = new VectorNodeSerialization();
    }

    /// <inheritdoc/>
    public override void Deserialize(VectorArcSegmentDefinition target, FormatReaderBase reader)
    {
        target.CurveAxisX = reader.ReadPoint2(nameof(VectorArcSegmentDefinition.CurveAxisX), new Point2(1f, 0f));
        target.CurveAxisY = reader.ReadPoint2(nameof(VectorArcSegmentDefinition.CurveAxisY), new Point2(0f, 1f));
        VectorArcGeometry.SetCurveTransform(target, VectorArcGeometry.GetCurveTransform(target));

        if (reader.Contains(nameof(VectorArcSegmentDefinition.ControlNode0)))
        {
            var nodeReader = reader.Read(nameof(VectorArcSegmentDefinition.ControlNode0));
            _nodeSerialization.Deserialize(target.ControlNode0, nodeReader!);
        }

        if (reader.Contains(nameof(VectorArcSegmentDefinition.ControlNode1)))
        {
            var nodeReader = reader.Read(nameof(VectorArcSegmentDefinition.ControlNode1));
            _nodeSerialization.Deserialize(target.ControlNode1, nodeReader!);
        }
    }

    /// <inheritdoc/>
    public override void Serialize(VectorArcSegmentDefinition source, FormatWriterBase writer)
    {
        if (source.CurveAxisX != new Point2(1f, 0f) || source.CurveAxisY != new Point2(0f, 1f))
        {
            writer.WritePoint2(nameof(VectorArcSegmentDefinition.CurveAxisX), source.CurveAxisX);
            writer.WritePoint2(nameof(VectorArcSegmentDefinition.CurveAxisY), source.CurveAxisY);
        }

        var nodeWriter0 = writer.CreateWriter();
        _nodeSerialization.Serialize(source.ControlNode0, nodeWriter0);
        writer.Write(nameof(VectorArcSegmentDefinition.ControlNode0), nodeWriter0);

        var nodeWriter1 = writer.CreateWriter();
        _nodeSerialization.Serialize(source.ControlNode1, nodeWriter1);
        writer.Write(nameof(VectorArcSegmentDefinition.ControlNode1), nodeWriter1);
    }
}
