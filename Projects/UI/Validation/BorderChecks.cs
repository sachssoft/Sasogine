using Sachssoft.Engine.Controls.Brushes;
using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls;
using Sachssoft.Engine.Controls.Drawing;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine.Controls.Styling;
using System;
using System.IO;
using System.Text;

/// <summary>Checks native border ownership, content insets, style updates and skin frame lookup.</summary>
internal static class BorderChecks
{
    /// <summary>Runs the border checks with the shared layout context.</summary>
    /// <param name="check">Assertion callback.</param>
    /// <param name="layout">Shared control layout context.</param>
    internal static void Run(Action<bool, string> check, ControlLayoutContext layout)
    {
        var child = new Panel();
        var border = new Border { Content = child, Padding = new Insets2(6), BorderThickness = 2 };
        using var workspace = new Workspace(border);
        var frame = new ControlInputFrame(new Size2(200, 100), TimeSpan.Zero);
        workspace.Update(frame, layout);
        check(workspace.Registry.Create("Border") is Border, "Border has a typed registry factory");
        check(!border.IsFocusable && border.ContentHorizontalAlignment == LayoutAlignment.Stretch && border.ContentVerticalAlignment == LayoutAlignment.Stretch, "Border defaults to passive, stretched content");
        check(child.Parent == border && border.Children.Count == 1, "Border retains one native content presenter");
        CheckInsets(8);
        border.BorderThickness = 4;
        workspace.Update(frame, layout);
        CheckInsets(10);
        border.Content = null;
        workspace.Update(frame, layout);
        check(child.Parent is null && border.Children.Count == 0, "Border releases its content");
        border.Content = child;
        border.Padding = Insets2.Zero;
        border.BorderThickness = 0;
        border.ResetStyleProperty(nameof(Border.Padding));
        border.ResetStyleProperty(nameof(Border.BorderThickness));

        const string atlasXml = """
            <TextureAtlas imagePath="border.png" width="32" height="32">
              <sprite n="frame" x="0" y="0" w="32" h="32" />
            </TextureAtlas>
            """;
        const string skinXml = """
            <UiSkin name="BorderChecks" atlas="border.atlas.xml">
              <Regions><Region key="frame" frame="frame" mode="NineSlice" slice="6,6,6,6" /></Regions>
              <Styles>
                <Style key="Control" />
                <Style key="ContentControl" basedOn="Control" />
                <Style key="Border" basedOn="ContentControl" />
                <Style key="Border.Test" basedOn="Border">
                  <Value property="Padding" value="9" />
                  <Value property="Background" value="#372A20" />
                  <Value property="ContentHorizontalAlignment" value="Stretch" />
                  <Value property="ContentVerticalAlignment" value="Stretch" />
                  <Part name="Frame"><State name="Normal" region="frame" /></Part>
                </Style>
              </Styles>
            </UiSkin>
            """;
        using var atlasStream = new MemoryStream(Encoding.UTF8.GetBytes(atlasXml));
        using var skinStream = new MemoryStream(Encoding.UTF8.GetBytes(skinXml));
        using var skin = ControlSkin.Read(skinStream, atlasStream);
        workspace.SetSkin(skin);
        border.StyleId = "Border.Test";
        workspace.Update(frame, layout);
        check(border.Background.ToColor() == new Color(55, 42, 32) && border.Padding.Equals(new Insets2(9)), "Border style resolves background and padding from XML");
        check(skin.Find(border, "Frame", "Normal", workspace.Registry.Styles, out SkinRegion? region) && region == skin["frame"], "Border resolves its independent native skin frame");
        CheckInsets(9);
        workspace.Registry.Styles["Border.Test"]["ContentHorizontalAlignment"] = "Center";
        workspace.Update(frame, layout);
        check(border.ContentHorizontalAlignment == LayoutAlignment.Center, "Border retains live native content alignment styles");

        void CheckInsets(float inset)
        {
            Bounds2 outer = border.Bounds;
            Bounds2 inner = child.Bounds;
            check(MathF.Abs(inner.X - outer.X - inset) < .01f && MathF.Abs(inner.Y - outer.Y - inset) < .01f &&
                MathF.Abs(inner.Width - outer.Width + inset * 2f) < .01f && MathF.Abs(inner.Height - outer.Height + inset * 2f) < .01f,
                "Border reserves padding and solid outline without changing child stretch");
        }
    }
}
