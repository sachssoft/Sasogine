using Microsoft.Xna.Framework;
using Sachssoft.Documents.Formats.Json;
using Sachssoft.Engine;
using Sachssoft.Engine.Components.Tools;

namespace Sachssoft.Sasogine.SelectionToolTests;

/// <summary>Runs graphics-free regression checks for selection skew and vector geometry.</summary>
internal static class SkewChecks
{
    /// <summary>Runs all checks, failing the process if an invariant is violated.</summary>
    public static void Run()
    {
        CheckMatrices();
        CheckHandles();
        CheckCurvesAndSerialization();
        CheckSharedBezierNodes();
        Console.WriteLine("All selection skew regression checks passed.");
    }

    /// <summary>Checks affine composition, inverse mapping, fitted bounds and zero-skew compatibility.</summary>
    private static void CheckMatrices()
    {
        var target = new SkewSelectionDefinition();
        var layer = new SelectionToolTransformLayer();
        var normalized = new Vector2(.3f, .7f);
        Vector2 local = normalized * target.Size.ToVector2();
        Vector2 scaled = local * target.Scale;
        Vector2 pivot = target.Size.ToVector2() * target.Scale * target.RotationPivot.ToVector2();
        Vector2 sheared = new(scaled.X + target.Skew.X * scaled.Y, scaled.Y + target.Skew.Y * scaled.X);
        Vector2 expected = Vector2.Transform(sheared - pivot, Matrix.CreateRotationZ(target.Rotation)) +
            pivot + target.Position.ToVector2();
        Matrix matrix = target.ToMatrix();

        Near(Vector2.Transform(normalized, matrix), expected, "Affine matrix composition");
        Point2 transformed = layer.Transform(new Point2(local), null, target);
        Near(transformed.ToVector2() + target.Position.ToVector2(), expected, "Layer transform");
        Near(layer.InverseTransform(transformed, null, target).ToVector2(), local, "Inverse transform");

        Vector2[] corners = [Vector2.Zero, Vector2.UnitX, Vector2.One, Vector2.UnitY];
        Vector2[] world = corners.Select(p => Vector2.Transform(p, matrix)).ToArray();
        Require(target.FitBoundsPreserveRotation(new IReadOnlyList<Vector2>[] { world }), "Bounds fitting failed");

        for (int i = 0; i < corners.Length; i++)
            Near(Vector2.Transform(corners[i], target.ToMatrix()), world[i], "Fitted corner");

        var legacy = new TestSelectionDefinition();
        target = new SkewSelectionDefinition { Skew = Vector2.Zero };

        foreach (var corner in corners)
            Near(Vector2.Transform(corner, target.ToMatrix()), Vector2.Transform(corner, legacy.ToMatrix()), "Zero-skew compatibility");
    }

    /// <summary>Checks opt-in handles, locked targets, anchored edges, cancellation and grid snapping.</summary>
    private static void CheckHandles()
    {
        var layer = new SelectionToolTransformLayer();
        var context = new SelectionToolLayerContext(false, new Size2(10f), false, 0f, false, Vector2.Zero, 8f);
        var target = new SkewSelectionDefinition();
        layer.OnTargetInvalidated(context, null, target);
        var handles = layer.Nodes.Where(n => n.Shape is SelectionToolNodeShape.SkewHorizontal or SelectionToolNodeShape.SkewVertical).ToArray();
        Require(handles.Length == 4, "Expected four skew handles");

        foreach (var handle in handles)
        {
            Require(layer.AllowHandle(handle, null, target), "Opt-in handle disabled");
            Require(!layer.AllowHandle(handle, null, new TestSelectionDefinition()), "Legacy handle enabled");
            target.IsLocked = true;
            Require(!layer.AllowHandle(handle, null, target), "Locked handle enabled");
            target.IsLocked = false;
        }

        Vector2[][] oppositeEdges =
        [
            [Vector2.UnitY, Vector2.One],
            [Vector2.Zero, Vector2.UnitX],
            [Vector2.UnitX, Vector2.One],
            [Vector2.Zero, Vector2.UnitY]
        ];

        for (int i = 0; i < handles.Length; i++)
        {
            var handle = handles[i];
            Matrix before = target.ToMatrix();
            Vector2 originalSkew = target.Skew;
            Vector2 originalPosition = target.Position.ToVector2();
            Vector2 displacement = Vector2.Transform(i < 2 ? new Vector2(11f, 0f) : new Vector2(0f, 11f),
                Matrix.CreateRotationZ(target.Rotation));

            layer.BeginNodeInteraction(context, handle, null, target, Point2.Zero);
            layer.OnNodeInteract(context, handle, null, target, null, null, new Point2(displacement), displacement);
            Require(target.Skew != originalSkew, "Drag did not change skew");

            foreach (var corner in oppositeEdges[i])
                Near(Vector2.Transform(corner, target.ToMatrix()), Vector2.Transform(corner, before), "Opposite edge moved");

            layer.CancelNodeInteraction();
            layer.EndNodeInteraction();
            Near(target.Skew, originalSkew, "Cancel skew");
            Near(target.Position.ToVector2(), originalPosition, "Cancel position");
        }

        target = new SkewSelectionDefinition { Skew = Vector2.Zero, Size = new Size2(100f), Scale = Vector2.One, Rotation = 0f };
        var snapping = new SelectionToolLayerContext(true, new Size2(10f), false, 0f, false, Vector2.Zero, 8f);
        layer.OnTargetInvalidated(snapping, null, target);
        layer.BeginNodeInteraction(snapping, handles[1], null, target, Point2.Zero);
        layer.OnNodeInteract(snapping, handles[1], null, target, null, null, new Point2(13f, 0f), new Vector2(13f, 0f));
        Near(target.Skew, new Vector2(.1f, 0f), "Grid snap");
        layer.CompleteNodeInteraction();
        layer.EndNodeInteraction();

        target.Skew = new Vector2(.2f, 1f);
        layer.BeginNodeInteraction(context, handles[1], null, target, Point2.Zero);
        layer.OnNodeInteract(context, handles[1], null, target, null, null, new Point2(100f, 0f), new Vector2(100f, 0f));
        Near(target.Skew, new Vector2(.2f, 1f), "Singular crossing must be rejected");
        layer.EndNodeInteraction();
    }

    /// <summary>Checks affine curve geometry, singular transform rejection and persistent segment identity.</summary>
    private static void CheckCurvesAndSerialization()
    {
        var definition = new VectorShapeDefinition();
        var circularPath = new VectorPathDefinition();
        circularPath.Start.Position = new Point2(-10f, 0f);
        var circular = new VectorCircularArcSegmentDefinition();
        circular.ControlNode.Position = new Point2(0f, 10f);
        circular.Node.Position = new Point2(10f, 0f);
        circularPath.Segments.Add(circular);

        var ellipticalPath = new VectorPathDefinition();
        ellipticalPath.Start.Position = new Point2(-10f, 0f);
        var elliptical = new VectorArcSegmentDefinition();
        elliptical.ControlNode0.Position = new Point2(0f, 10f);
        elliptical.ControlNode1.Position = new Point2(0f, 5f);
        elliptical.Node.Position = new Point2(10f, 0f);
        ellipticalPath.Segments.Add(elliptical);

        var line = new VectorLineSegmentDefinition();
        line.Node.Position = new Point2(14f, 3f);
        ellipticalPath.Segments.Add(line);
        definition.Paths.Add(circularPath);
        definition.Paths.Add(ellipticalPath);

        var shape = new VectorShape(definition);
        Matrix delta = MatrixUtils.CreateSkew(.5f, -.2f) * Matrix.CreateScale(1.3f, .75f, 1f) *
            Matrix.CreateRotationZ(.3f) * Matrix.CreateTranslation(12f, 7f, 0f);
        Require(shape.TryApplyTransform(delta), "Affine curve transform rejected");
        Matrix inverse = Matrix.Invert(delta);

        for (int i = 0; i < 2; i++)
        {
            var path = shape.Paths[i];
            var samples = path.Segments[0].GetVertices(path.Start.Position, .5f);
            Require(samples.Length > 10, "Curve sampling lost interior vertices");

            foreach (var sample in samples)
            {
                Vector2 original = Vector2.Transform(sample.ToVector2(), inverse);
                float yRadius = i == 0 ? 10f : 5f;
                float radiusSquared = original.X * original.X / 100f + original.Y * original.Y / (yRadius * yRadius);
                Require(float.IsFinite(radiusSquared) && MathF.Abs(radiusSquared - 1f) < .02f, "Affine arc geometry changed");
            }
        }

        Point2 endpoint = circular.Node.Position;
        Require(!shape.TryApplyTransform(Matrix.CreateScale(0f, 1f, 1f)), "Singular curve transform accepted");
        Near(circular.Node.Position.ToVector2(), endpoint.ToVector2(), "Rejected transform modified endpoint");

        var serializer = new VectorShapeSerialization();
        var formatter = new JsonDocumentFormatter();
        serializer.Serialize(definition, formatter.Writer);
        using var stream = new MemoryStream();
        formatter.SaveTo(stream);
        stream.Position = 0;
        var restoredFormatter = new JsonDocumentFormatter();
        restoredFormatter.LoadFrom(stream);
        var restoredDefinition = new VectorShapeDefinition();
        serializer.Deserialize(restoredDefinition, restoredFormatter.Reader);
        Require(restoredDefinition.Paths.Count == 2, "Path count changed during serialization");
        var restored = new VectorShape(restoredDefinition);

        for (int i = 0; i < shape.Paths.Count; i++)
        {
            var originalPath = shape.Paths[i];
            var restoredPath = restored.Paths[i];
            Require(originalPath.Segments.Count == restoredPath.Segments.Count, "Segment count changed during serialization");
            Point2 originalStart = originalPath.Start.Position;
            Point2 restoredStart = restoredPath.Start.Position;
            Near(restoredStart.ToVector2(), originalStart.ToVector2(), "Start node roundtrip");

            for (int j = 0; j < originalPath.Segments.Count; j++)
            {
                var original = originalPath.Segments[j];
                var copy = restoredPath.Segments[j];
                Require(original.Definition.GetType() == copy.Definition.GetType(), "Segment type changed during serialization");
                Near(copy.Node.Position.ToVector2(), original.Node.Position.ToVector2(), "Endpoint roundtrip");
                var originalVertices = original.GetVertices(originalStart, .5f);
                var restoredVertices = copy.GetVertices(restoredStart, .5f);
                Require(originalVertices.Length == restoredVertices.Length, "Sample count changed during serialization");

                for (int k = 0; k < originalVertices.Length; k++)
                    Near(restoredVertices[k].ToVector2(), originalVertices[k].ToVector2(), "Curve sample roundtrip");

                originalStart = original.Node.Position;
                restoredStart = copy.Node.Position;
            }
        }

        var legacyFormatter = new JsonDocumentFormatter();
        var arcSerializer = new VectorArcSegmentSerialization();
        arcSerializer.Serialize(new VectorArcSegmentDefinition(), legacyFormatter.Writer);
        arcSerializer.Deserialize(elliptical, legacyFormatter.Reader);
        Near(elliptical.CurveAxisX.ToVector2(), Vector2.UnitX, "Legacy curve x axis");
        Near(elliptical.CurveAxisY.ToVector2(), Vector2.UnitY, "Legacy curve y axis");

        var invalidArcFormatter = new JsonDocumentFormatter();
        var invalidArc = new VectorArcSegmentDefinition { CurveAxisX = Point2.Zero };
        arcSerializer.Serialize(invalidArc, invalidArcFormatter.Writer);
        var restoredArc = new VectorArcSegmentDefinition();
        arcSerializer.Deserialize(restoredArc, invalidArcFormatter.Reader);
        Near(restoredArc.CurveAxisX.ToVector2(), Vector2.UnitX, "Singular elliptical curve x axis must be reset");
        Near(restoredArc.CurveAxisY.ToVector2(), Vector2.UnitY, "Singular elliptical curve y axis must be reset");

        var invalidCircularFormatter = new JsonDocumentFormatter();
        var circularSerializer = new VectorCircularArcSegmentSerialization();
        var invalidCircular = new VectorCircularArcSegmentDefinition { CurveAxisY = new Point2(2f, 0f) };
        circularSerializer.Serialize(invalidCircular, invalidCircularFormatter.Writer);
        var restoredCircular = new VectorCircularArcSegmentDefinition();
        circularSerializer.Deserialize(restoredCircular, invalidCircularFormatter.Reader);
        Near(restoredCircular.CurveAxisX.ToVector2(), Vector2.UnitX, "Singular circular curve x axis must be reset");
        Near(restoredCircular.CurveAxisY.ToVector2(), Vector2.UnitY, "Singular circular curve y axis must be reset");
    }

    /// <summary>Checks that shared cubic nodes are transformed once and quadratic control geometry remains affine.</summary>
    private static void CheckSharedBezierNodes()
    {
        var cubic = new VectorCubicBezierSegmentDefinition();
        cubic.ControlNode0.Position = new Point2(2, 8);
        cubic.ControlNode1.Position = new Point2(9, -3);
        cubic.Node.Position = new Point2(14, 2);
        var quadratic = new VectorQuadraticBezierSegmentDefinition();
        quadratic.ControlNode.Position = new Point2(20, 10);
        quadratic.Node.Position = new Point2(25, 4);
        var firstPath = new VectorPathDefinition();
        firstPath.Segments.Add(cubic);
        firstPath.Segments.Add(quadratic);
        var secondPath = new VectorPathDefinition();
        secondPath.Start.Position = new Point2(1, 3);
        secondPath.Segments.Add(cubic);
        var definition = new VectorShapeDefinition();
        definition.Paths.Add(firstPath);
        definition.Paths.Add(secondPath);
        var shape = new VectorShape(definition);
        Matrix delta = MatrixUtils.CreateSkew(.25f, -.3f) * Matrix.CreateScale(1.7f, .8f, 1f) *
            Matrix.CreateRotationZ(.4f) * Matrix.CreateTranslation(7, -9, 0);
        VectorNodeDefinition[] nodes = [cubic.ControlNode0, cubic.ControlNode1, cubic.Node,
            quadratic.ControlNode, quadratic.Node, firstPath.Start, secondPath.Start];
        Vector2[] expected = nodes.Select(node => Vector2.Transform(node.Position.ToVector2(), delta)).ToArray();
        Require(shape.TryApplyTransform(delta), "Shared Bezier transformation failed");

        for (int i = 0; i < nodes.Length; i++)
            Near(nodes[i].Position.ToVector2(), expected[i], "Shared Bezier node transformed more than once");

        Near(shape.Paths[0].Segments[0].Node.Position.ToVector2(), expected[2], "First shared endpoint cache");
        Near(shape.Paths[1].Segments[0].Node.Position.ToVector2(), expected[2], "Second shared endpoint cache");
    }

    /// <summary>Requires two finite vectors to agree within the coordinate tolerance.</summary>
    /// <param name="actual">The computed coordinates.</param>
    /// <param name="expected">The expected coordinates.</param>
    /// <param name="message">The failure description.</param>
    private static void Near(Vector2 actual, Vector2 expected, string message)
    {
        float distance = Vector2.Distance(actual, expected);
        Require(float.IsFinite(distance) && distance < .002f, $"{message}: expected {expected}, got {actual}");
    }

    /// <summary>Throws when a regression invariant is violated.</summary>
    /// <param name="condition">The invariant to check.</param>
    /// <param name="message">The failure description.</param>
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }
}
