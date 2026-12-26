using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls;
using Sachssoft.Engine.Controls.Brushes;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Controls.Styling;
using System;
using System.IO;
using System.Text;

/// <summary>Verifies named brush registration, original skin baselines and skin-part observation.</summary>
internal static class SkinBrushRegistryChecks
{
    /// <summary>Runs registry and workspace brush checks without a graphics device.</summary>
    /// <param name="check">The assertion callback.</param>
    /// <param name="layout">The test layout context.</param>
    internal static void Run(Action<bool, string> check, ControlLayoutContext layout)
    {
        CheckRegistry(check);
        var frame = new ControlInputFrame(new Size2(400, 300), TimeSpan.Zero);
        CheckNamedStyle(check, layout, frame);
        CheckSkinParts(check, layout, frame);
    }

    /// <summary>Checks registration revisions, fallback shadowing and cycle rejection.</summary>
    /// <param name="check">The assertion callback.</param>
    private static void CheckRegistry(Action<bool, string> check)
    {
        var registry = new BrushRegistry();
        var fallback = new BrushRegistry();
        var original = Color.Red.ToBrush();
        var replacement = Color.Blue.ToBrush();
        fallback.Register("accent", original);
        registry.SetFallback(fallback);
        long revision = registry.Revision;
        check(ReferenceEquals(registry["accent"], original), "A fallback brush is resolved");
        registry.SetFallback(fallback);
        original.Opacity = .5f;
        check(registry.Revision == revision, "Brush value changes and identical fallback assignments leave registration revisions unchanged");

        registry.Set("accent", original);
        revision = registry.Revision;
        registry.Set("accent", original);
        registry.ReplaceLocal(registry);
        var same = new BrushRegistry();
        same.Register("accent", original);
        registry.ReplaceLocal(same);
        check(registry.Revision == revision && registry.Count == 1, "Identical local mappings do not change the registry revision");

        fallback.Set("accent", replacement);
        check(registry.Revision > revision && ReferenceEquals(registry["accent"], original), "Local entries shadow changed fallback entries");
        revision = registry.Revision;
        check(registry.Remove("accent") && registry.Revision > revision && ReferenceEquals(registry["accent"], replacement),
            "Removing a local override reveals the current fallback");

        bool rejected = false;
        try { fallback.SetFallback(registry); }
        catch (InvalidOperationException) { rejected = true; }
        check(rejected && ReferenceEquals(registry["accent"], replacement), "A cyclic fallback is rejected without changing valid registrations");
    }

    /// <summary>Checks named style resolution, local overrides and visual-only invalidation.</summary>
    /// <param name="check">The assertion callback.</param>
    /// <param name="layout">The test layout context.</param>
    /// <param name="frame">The idle input frame.</param>
    private static void CheckNamedStyle(Action<bool, string> check, ControlLayoutContext layout, ControlInputFrame frame)
    {
        var first = Color.Red.ToBrush();
        var second = Color.Blue.ToBrush();
        var local = Color.Green.ToBrush();
        var styled = new MeasureProbe { StyleId = "NamedBrush" };
        var overridden = new MeasureProbe { StyleId = "NamedBrush", Background = local };
        var root = new Panel();
        root.Add(styled);
        root.Add(overridden);
        using var workspace = new Workspace(root);
        workspace.Registry.Brushes.Register("accent", first);
        workspace.Styles.Register(new Style("NamedBrush", "Control") { [nameof(Control.Background)] = "{Brush accent}" });
        workspace.Update(frame, layout);
        int measures = styled.Measurements;
        workspace.Registry.Brushes.Set("accent", second);
        workspace.Update(frame, layout);
        check(ReferenceEquals(styled.Background, second) && ReferenceEquals(overridden.Background, local),
            "Registry replacement refreshes named values but preserves local brushes");
        check(styled.Measurements == measures, "A purely visual registry replacement does not remeasure a control");
        ulong revision = styled.VisualRevision;
        first.Color = Color.Purple;
        check(styled.VisualRevision == revision, "The replaced named brush is no longer observed");
        second.Opacity = .5f;
        check(styled.VisualRevision > revision, "The new named brush is observed");
        overridden.ResetStyleProperty(nameof(Control.Background));
        workspace.Update(frame, layout);
        check(ReferenceEquals(overridden.Background, second), "Resetting a local override resolves the latest named brush");
    }

    /// <summary>Loads a metadata-only skin with shared and orientation-specific brush parts.</summary>
    /// <returns>The caller-owned test skin.</returns>
    private static ControlSkin ReadSkin()
    {
        const string manifest = """
            <UiSkin name="BrushProbe" atlas="probe.atlas.xml">
              <Brushes>
                <SolidColorBrush key="accent" color="#FF0000"/>
                <SolidColorBrush key="part" color="#00FF00"/>
                <SolidColorBrush key="selected" color="#0000FF"/>
                <SolidColorBrush key="horizontal" color="#FFFF00"/>
                <SolidColorBrush key="vertical" color="#FF00FF"/>
              </Brushes>
              <Styles>
                <Style key="Control"/>
                <Style key="Button" basedOn="Control">
                  <Value property="Background" value="{Brush accent}"/>
                  <Part name="Background"><State name="Normal" brush="{Brush part}"/></Part>
                </Style>
                <Style key="ListBox" basedOn="Control">
                  <Part name="Item"><State name="Selected" brush="{Brush selected}"/></Part>
                </Style>
                <Style key="Slider.Horizontal" basedOn="Control">
                  <Part name="Track"><State name="Normal" brush="{Brush horizontal}"/></Part>
                </Style>
                <Style key="Slider.Vertical" basedOn="Control">
                  <Part name="Track"><State name="Normal" brush="{Brush vertical}"/></Part>
                </Style>
              </Styles>
            </UiSkin>
            """;
        const string atlas = "<TextureAtlas imagePath='probe.png' width='1' height='1'/>";
        using var manifestStream = new MemoryStream(Encoding.UTF8.GetBytes(manifest));
        using var atlasStream = new MemoryStream(Encoding.UTF8.GetBytes(atlas));
        return ControlSkin.Read(manifestStream, atlasStream);
    }

    /// <summary>Checks baseline refresh, explicit style part observation and skin switching.</summary>
    /// <param name="check">The assertion callback.</param>
    /// <param name="layout">The test layout context.</param>
    /// <param name="frame">The idle input frame.</param>
    private static void CheckSkinParts(Action<bool, string> check, ControlLayoutContext layout, ControlInputFrame frame)
    {
        using var skin = ReadSkin();
        using var otherSkin = ReadSkin();
        var button = new Button();
        var item = new ItemContainer("Row");
        var slider = new Slider();
        var unrelated = new MeasureProbe();
        var root = new Panel();
        root.Add(button);
        root.Add(item);
        root.Add(slider);
        root.Add(unrelated);
        using var workspace = new Workspace(root);
        workspace.SetSkin(skin);
        workspace.Update(frame, layout);

        var registry = workspace.Registry;
        Brush? Baseline() => registry.SkinBrushes["Button"][nameof(Control.Background)];
        check(ReferenceEquals(Baseline(), skin.Brushes["accent"]) && ReferenceEquals(button.Background, Baseline()),
            "The original skin baseline resolves the named brush");
        var replacement = Color.Orange.ToBrush();
        skin.Brushes.Set("accent", replacement);
        workspace.Update(frame, layout);
        check(ReferenceEquals(button.Background, replacement) && ReferenceEquals(Baseline(), replacement),
            "Replacing a skin brush refreshes styles and their original baselines");

        var local = Color.Purple.ToBrush();
        button.Background = local;
        registry.Brushes.Set("accent", local);
        workspace.Update(frame, layout);
        check(ReferenceEquals(button.Background, local) && ReferenceEquals(Baseline(), local), "Application brush names override skin names");
        registry.Brushes.Remove("accent");
        workspace.Update(frame, layout);
        check(ReferenceEquals(button.Background, local) && ReferenceEquals(Baseline(), replacement), "Removing a name override preserves control-local values");

        button.ResetStyleProperty(nameof(Control.Background));
        workspace.Update(frame, layout);
        var part = (SolidColorBrush)skin.Brushes["part"];
        ulong buttonRevision = button.VisualRevision;
        ulong unrelatedRevision = unrelated.VisualRevision;
        part.Opacity = .5f;
        check(button.VisualRevision > buttonRevision && unrelated.VisualRevision == unrelatedRevision && button.HasValidMeasure,
            "Mutating a skin-only part invalidates its consumer without measuring unrelated controls");

        var newPart = Color.Cyan.ToBrush();
        skin.Brushes.Set("part", newPart);
        workspace.Update(frame, layout);
        buttonRevision = button.VisualRevision;
        part.Color = Color.Gold;
        check(button.VisualRevision == buttonRevision, "Replaced skin part brushes are unsubscribed");
        newPart.Opacity = .5f;
        check(button.VisualRevision > buttonRevision, "Replacement skin part brushes are observed");

        skin.Brushes.Remove("part");
        workspace.Update(frame, layout);
        buttonRevision = button.VisualRevision;
        newPart.Color = Color.Pink;
        check(button.VisualRevision == buttonRevision, "Removing a skin part registration releases its brush");
        skin.Brushes.Register("part", newPart);
        workspace.Update(frame, layout);
        buttonRevision = button.VisualRevision;
        newPart.Opacity = .75f;
        check(button.VisualRevision > buttonRevision, "Restoring a skin part registration restores observation");

        ulong itemRevision = item.VisualRevision;
        buttonRevision = button.VisualRevision;
        ((SolidColorBrush)skin.Brushes["selected"]).Opacity = .5f;
        check(item.VisualRevision > itemRevision && button.VisualRevision == buttonRevision, "Shared explicit style parts are observed by their consumers");

        var horizontal = (SolidColorBrush)skin.Brushes["horizontal"];
        var vertical = (SolidColorBrush)skin.Brushes["vertical"];
        ulong sliderRevision = slider.VisualRevision;
        horizontal.Opacity = .5f;
        check(slider.VisualRevision > sliderRevision, "A horizontal slider observes its orientation-specific part");
        slider.Orientation = Orientation.Vertical;
        workspace.Update(frame, layout);
        sliderRevision = slider.VisualRevision;
        horizontal.Opacity = .75f;
        check(slider.VisualRevision == sliderRevision, "Changing orientation releases the previous brush");
        vertical.Opacity = .5f;
        check(slider.VisualRevision > sliderRevision, "Changing orientation observes the new brush");

        registry.Styles["Button"][nameof(Control.Background)] = local;
        skin.Brushes.Remove("accent");
        workspace.Update(frame, layout);
        check(ReferenceEquals(button.Background, local) && Baseline() is null, "A missing historical baseline does not replace a subsequent application style");
        skin.Brushes.Register("accent", replacement);
        workspace.Update(frame, layout);
        check(ReferenceEquals(button.Background, local) && ReferenceEquals(Baseline(), replacement),
            "Restored names refresh the historical baseline rather than capturing application styles");

        button.Background = local;
        registry.Brushes.Set("accent", replacement);
        workspace.SetSkin(otherSkin);
        workspace.Update(frame, layout);
        check(ReferenceEquals(button.Background, local) && ReferenceEquals(registry.Brushes["accent"], replacement),
            "Skin switching preserves both control-local and registry-local brushes");
        buttonRevision = button.VisualRevision;
        newPart.Color = Color.Brown;
        check(button.VisualRevision == buttonRevision, "A skin switch releases old skin part subscriptions");
        ((SolidColorBrush)otherSkin.Brushes["part"]).Opacity = .5f;
        check(button.VisualRevision > buttonRevision, "A skin switch observes the replacement skin's parts");
    }
}
