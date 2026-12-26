using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls;
using Sachssoft.Engine.Controls.Brushes;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Controls.Styling;
using Sachssoft.Engine.Graphics;
using System;

/// <summary>Verifies event-driven invalidation and ownership of borrowed visual brushes.</summary>
internal static class BrushInvalidationChecks
{
    /// <summary>Runs lifecycle, style and specialized brush observation checks.</summary>
    /// <param name="check">The assertion callback.</param>
    /// <param name="layout">The fixed test layout context.</param>
    internal static void Run(Action<bool, string> check, ControlLayoutContext layout)
    {
        var frame = new ControlInputFrame(new Size2(400, 300), TimeSpan.Zero);
        CheckSharedBrushes(check, layout, frame);
        CheckStyleBrushes(check, layout, frame);
        CheckTextureBrush(check, layout, frame);
        CheckScriptTokenBrushes(check, layout, frame);
        CheckChartBrushes(check, layout, frame);
        CheckTimelineBrushes(check, layout, frame);
        CheckSpecializedBrushes(check, layout, frame);
    }

    /// <summary>Checks shared brushes, repeated properties, replacements and attachment lifecycle.</summary>
    /// <param name="check">The assertion callback.</param>
    /// <param name="layout">The fixed layout context.</param>
    /// <param name="frame">The idle input frame.</param>
    private static void CheckSharedBrushes(Action<bool, string> check, ControlLayoutContext layout, ControlInputFrame frame)
    {
        var shared = Color.Red.ToBrush();
        var first = new MeasureProbe { Background = shared, Border = shared };
        var second = new MeasureProbe { Foreground = shared };
        var root = new TextLayoutProbePanel();
        root.Add(first);
        root.Add(second);
        using var workspace = new Workspace(root);
        workspace.Update(frame, layout);

        int firstMeasures = first.Measurements;
        int secondMeasures = second.Measurements;
        ulong firstRevision = first.VisualRevision;
        ulong secondRevision = second.VisualRevision;
        ulong rootRevision = root.VisualRevision;
        shared.Color = Color.Blue;
        check(first.VisualRevision > firstRevision && second.VisualRevision > secondRevision &&
            root.VisualRevision > rootRevision, "A shared brush invalidates every attached consumer and its ancestors");
        workspace.Update(frame, layout);
        check(first.Measurements == firstMeasures && second.Measurements == secondMeasures,
            "Mutating a brush does not remeasure its consumers");

        firstRevision = first.VisualRevision;
        shared.Color = Color.Blue;
        check(first.VisualRevision == firstRevision, "Assigning an unchanged brush value does not invalidate");

        first.Background = Color.White.ToBrush();
        workspace.Update(frame, layout);
        firstRevision = first.VisualRevision;
        shared.Opacity = .5f;
        check(first.VisualRevision > firstRevision, "Replacing one property preserves observation through another property");

        first.Border = Color.Black.ToBrush();
        workspace.Update(frame, layout);
        firstRevision = first.VisualRevision;
        secondRevision = second.VisualRevision;
        shared.Color = Color.Green;
        check(first.VisualRevision == firstRevision && second.VisualRevision > secondRevision,
            "Replacing the last reference unsubscribes only that consumer");

        root.Remove(second);
        workspace.Update(frame, layout);
        secondRevision = second.VisualRevision;
        shared.Color = Color.Yellow;
        check(second.VisualRevision == secondRevision, "A removed control no longer observes its brush");

        root.Add(second);
        workspace.Update(frame, layout);
        secondRevision = second.VisualRevision;
        shared.Opacity = .75f;
        check(second.VisualRevision > secondRevision, "Reattaching a control restores its brush observation");

        workspace.Dispose();
        secondRevision = second.VisualRevision;
        shared.Color = Color.Purple;
        check(second.VisualRevision == secondRevision, "Workspace disposal removes brush subscriptions");
    }

    /// <summary>Checks that named style brush subscriptions follow effective local overrides.</summary>
    /// <param name="check">The assertion callback.</param>
    /// <param name="layout">The fixed layout context.</param>
    /// <param name="frame">The idle input frame.</param>
    private static void CheckStyleBrushes(Action<bool, string> check, ControlLayoutContext layout, ControlInputFrame frame)
    {
        var styled = Color.Red.ToBrush();
        var local = Color.Blue.ToBrush();
        var control = new Button { StyleId = "BrushObservation" };
        using var workspace = new Workspace(control);
        workspace.Registry.Brushes.Register("test_accent", styled);
        workspace.Styles.Register(new Style("BrushObservation", "Button")
        {
            [nameof(Control.Background)] = "{Brush test_accent}"
        });
        workspace.Update(frame, layout);
        check(ReferenceEquals(control.Background, styled), "A named style resolves the registered brush instance");

        ulong revision = control.VisualRevision;
        styled.Opacity = .5f;
        check(control.VisualRevision > revision && control.HasValidMeasure, "A styled brush observes internal opacity changes");

        control.Background = local;
        workspace.Update(frame, layout);
        revision = control.VisualRevision;
        styled.Color = Color.Green;
        check(control.VisualRevision == revision, "A local brush override releases the ineffective styled brush");
        local.Opacity = .5f;
        check(control.VisualRevision > revision, "The effective local override is observed");

        control.ResetStyleProperty(nameof(Control.Background));
        workspace.Update(frame, layout);
        revision = control.VisualRevision;
        local.Color = Color.Yellow;
        check(control.VisualRevision == revision, "Resetting a local override removes its brush subscription");
        styled.Opacity = .75f;
        check(control.VisualRevision > revision && ReferenceEquals(control.Background, styled),
            "Resetting a local override restores observation of the styled brush");
    }

    /// <summary>Checks non-solid brushes without a graphics device.</summary>
    /// <param name="check">The assertion callback.</param>
    /// <param name="layout">The fixed layout context.</param>
    /// <param name="frame">The idle input frame.</param>
    private static void CheckTextureBrush(Action<bool, string> check, ControlLayoutContext layout, ControlInputFrame frame)
    {
        var brush = new TextureBrush(new BrushProbeTextureRegion());
        var control = new MeasureProbe { Background = brush };
        using var workspace = new Workspace(control);
        workspace.Update(frame, layout);

        ulong revision = control.VisualRevision;
        brush.Tint = Color.Red;
        check(control.VisualRevision > revision && control.HasValidMeasure, "Texture tint changes invalidate only visuals");
        workspace.Update(frame, layout);
        revision = control.VisualRevision;
        brush.AlphaMode = TextureAlphaMode.Straight;
        check(control.VisualRevision > revision && control.HasValidMeasure, "Texture alpha mode changes invalidate only visuals");
    }

    /// <summary>Checks observed syntax token brushes and their replacement after classification.</summary>
    /// <param name="check">The assertion callback.</param>
    /// <param name="layout">The fixed layout context.</param>
    /// <param name="frame">The idle input frame.</param>
    private static void CheckScriptTokenBrushes(Action<bool, string> check, ControlLayoutContext layout, ControlInputFrame frame)
    {
        var highlighter = new TestSyntaxHighlighter();
        highlighter.Spans.Add(new SyntaxSpan(0, 3, ScriptTokenKind.Keyword, Color.Red));
        var script = new ScriptTextBox { Text = "abc", Highlighter = highlighter };
        using var workspace = new Workspace(script);
        workspace.Update(frame, layout);

        var brush = (SolidColorBrush)script.Tokens[0].Foreground!;
        ulong revision = script.VisualRevision;
        brush.Color = Color.Blue;
        check(script.VisualRevision > revision && script.HasValidMeasure && highlighter.Calls == 1,
            "Mutating a token foreground invalidates without reclassifying or measuring syntax");

        highlighter.Spans[0] = new SyntaxSpan(0, 3, ScriptTokenKind.Keyword);
        script.InvalidateHighlighting();
        workspace.Update(frame, layout);
        revision = script.VisualRevision;
        brush.Opacity = .5f;
        check(script.VisualRevision == revision, "Reclassifying syntax releases obsolete token brushes");
    }

    /// <summary>Checks brush observation for chart series, reference lines and reference bands.</summary>
    /// <param name="check">The assertion callback.</param>
    /// <param name="layout">The fixed layout context.</param>
    /// <param name="frame">The idle input frame.</param>
    private static void CheckChartBrushes(Action<bool, string> check, ControlLayoutContext layout, ControlInputFrame frame)
    {
        var shared = Color.Red.ToBrush();
        var replacement = Color.Blue.ToBrush();
        var chart = new Chart();
        var series = new ChartSeries { Stroke = shared };
        var line = new ChartReferenceLine { Stroke = shared };
        var band = new ChartReferenceBand { Fill = shared };
        chart.Series.Add(series);
        chart.ReferenceLines.Add(line);
        chart.ReferenceBands.Add(band);
        using var workspace = new Workspace(chart);
        workspace.Update(frame, layout);

        ulong revision = chart.VisualRevision;
        shared.Color = Color.Green;
        check(chart.VisualRevision > revision && chart.HasValidMeasure, "Chart observes mutations of shared series and marker brushes");

        series.Stroke = replacement;
        chart.ReferenceLines.Clear();
        chart.ReferenceBands.Clear();
        workspace.Update(frame, layout);
        revision = chart.VisualRevision;
        shared.Opacity = .5f;
        check(chart.VisualRevision == revision, "Removed chart brush references no longer invalidate the chart");
        replacement.Opacity = .5f;
        check(chart.VisualRevision > revision, "Chart observes a newly assigned series brush");

        chart.Series.Clear();
        workspace.Update(frame, layout);
        revision = chart.VisualRevision;
        replacement.Color = Color.Purple;
        check(chart.VisualRevision == revision, "Removing the final chart item releases its brush");
    }

    /// <summary>Checks timeline item membership, brush replacement and detached track observation.</summary>
    /// <param name="check">The assertion callback.</param>
    /// <param name="layout">The fixed layout context.</param>
    /// <param name="frame">The idle input frame.</param>
    private static void CheckTimelineBrushes(Action<bool, string> check, ControlLayoutContext layout, ControlInputFrame frame)
    {
        var brush = Color.Red.ToBrush();
        var replacement = Color.Blue.ToBrush();
        var timeline = new TimelineControl();
        var track = new TimelineTrack();
        var item = new TimelineItem { Background = brush };
        track.Items.Add(item);
        timeline.Tracks.Add(track);
        using var workspace = new Workspace(timeline);
        workspace.Update(frame, layout);

        ulong revision = timeline.VisualRevision;
        brush.Color = Color.Green;
        check(timeline.VisualRevision > revision && timeline.HasValidMeasure, "Timeline observes an item background mutation");

        item.Background = replacement;
        workspace.Update(frame, layout);
        revision = timeline.VisualRevision;
        brush.Opacity = .5f;
        check(timeline.VisualRevision == revision, "Replacing a timeline item background removes the old subscription");
        replacement.Opacity = .5f;
        check(timeline.VisualRevision > revision, "Timeline observes the replacement background");

        timeline.Tracks.Remove(track);
        workspace.Update(frame, layout);
        revision = timeline.VisualRevision;
        replacement.Color = Color.Purple;
        check(timeline.VisualRevision == revision, "Removing a track releases its item brush subscriptions");

        timeline.Tracks.Add(track);
        workspace.Update(frame, layout);
        revision = timeline.VisualRevision;
        replacement.Opacity = .75f;
        check(timeline.VisualRevision > revision, "Restoring a track restores its item brush subscriptions");

        track.Items.Clear();
        workspace.Update(frame, layout);
        revision = timeline.VisualRevision;
        replacement.Color = Color.Orange;
        check(timeline.VisualRevision == revision, "Clearing a track releases its item brushes");
    }

    /// <summary>Checks additional style brushes declared by specialized controls.</summary>
    /// <param name="check">The assertion callback.</param>
    /// <param name="layout">The fixed layout context.</param>
    /// <param name="frame">The idle input frame.</param>
    private static void CheckSpecializedBrushes(Action<bool, string> check, ControlLayoutContext layout, ControlInputFrame frame)
    {
        var brush = Color.Red.ToBrush();
        var curve = new CurveControl { Grid = brush };
        var hyperlink = new Hyperlink { HoverForeground = brush };
        var toggle = new ToggleSwitch { Thumb = brush };
        var script = new ScriptTextBox { Keyword = brush };
        var window = new Window { Shadow = brush };
        var root = new Panel();
        root.Add(curve);
        root.Add(hyperlink);
        root.Add(toggle);
        root.Add(script);
        root.Add(window);
        using var workspace = new Workspace(root);
        workspace.Update(frame, layout);

        ulong curveRevision = curve.VisualRevision;
        ulong hyperlinkRevision = hyperlink.VisualRevision;
        ulong toggleRevision = toggle.VisualRevision;
        ulong scriptRevision = script.VisualRevision;
        ulong windowRevision = window.VisualRevision;
        brush.Opacity = .5f;
        check(curve.VisualRevision > curveRevision && hyperlink.VisualRevision > hyperlinkRevision &&
            toggle.VisualRevision > toggleRevision && script.VisualRevision > scriptRevision &&
            window.VisualRevision > windowRevision, "Specialized style brush properties observe shared brush mutations");
    }
}
