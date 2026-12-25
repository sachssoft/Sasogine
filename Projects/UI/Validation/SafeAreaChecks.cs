using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;
using Sachssoft.Engine.Controls.Input;
using Sachssoft.Engine;
using Sachssoft.Engine.Controls;

namespace Sachssoft.Engine.Controls.Validation;

/// <summary>
/// Validates native safe area conversion and viewport restriction without a graphics device.
/// </summary>
internal static class SafeAreaChecks
{
    /// <summary>
    /// Checks safe area defaults, scaling, clipping and changing client dimensions.
    /// </summary>
    /// <param name="check">The validation assertion callback.</param>
    internal static void Run(Action<bool, string> check)
    {
        using var workspace = new Workspace(new TextBlock());
        check(!workspace.RespectSafeArea, "Safe area must be disabled by default");

        var client = new Rectangle(0, 0, 1000, 500);
        var viewport = new Rectangle(0, 0, 1000, 500);
        var insets = new PixelInsets2(20, 30, 40, 50);

        check(Workspace.CalculateSafeAreaBounds(viewport, client, 1000, 500, PixelInsets2.Zero) == viewport,
            "Zero insets must preserve the viewport");

        check(Workspace.CalculateSafeAreaBounds(viewport, client, 1000, 500, insets) ==
            new Rectangle(20, 30, 940, 420), "Asymmetric insets must restrict all four edges");

        var retina = new Rectangle(0, 0, 2000, 1000);
        check(Workspace.CalculateSafeAreaBounds(retina, client, 2000, 1000, insets) ==
            new Rectangle(40, 60, 1880, 840), "Client insets must scale to backbuffer pixels");

        var scaled = new Rectangle(0, 0, 2000, 1500);
        check(Workspace.CalculateSafeAreaBounds(scaled, client, 2000, 1500, insets) ==
            new Rectangle(40, 90, 1880, 1260), "Horizontal and vertical scales must remain independent");

        var partial = new Rectangle(0, 100, 500, 400);
        check(Workspace.CalculateSafeAreaBounds(partial, client, 1000, 500, insets) ==
            new Rectangle(20, 100, 480, 350), "Partial viewports must intersect the safe area");

        var interior = new Rectangle(100, 100, 200, 200);
        check(Workspace.CalculateSafeAreaBounds(interior, client, 1000, 500, insets) == interior,
            "Viewports entirely inside the safe area must remain unchanged");

        check(Workspace.CalculateSafeAreaBounds(viewport, Rectangle.Empty, 1000, 500, insets) == viewport,
            "Unavailable client dimensions must preserve the viewport");

        check(Workspace.CalculateSafeAreaBounds(viewport, client, 0, 500, insets) == viewport,
            "Unavailable backbuffer dimensions must preserve the viewport");

        var covered = Workspace.CalculateSafeAreaBounds(viewport, client, 1000, 500,
            new PixelInsets2(600, 0, 600, 0));
        check(covered.Width == 0 || covered.Height == 0,
            "Overlapping insets must produce an empty usable area");

        var outside = Workspace.CalculateSafeAreaBounds(new Rectangle(0, 0, 10, 10),
            client, 1000, 500, insets);
        check(outside.Width == 0 || outside.Height == 0,
            "A viewport outside the safe area must be empty");

        var portrait = new Rectangle(0, 0, 500, 1000);
        check(Workspace.CalculateSafeAreaBounds(portrait, portrait, 500, 1000,
            new PixelInsets2(0, 60, 0, 20)) == new Rectangle(0, 60, 500, 920),
            "Orientation changes must use the current dimensions and insets");

        check(Workspace.CalculateSafeAreaBounds(viewport, client, 1000, 500,
            new PixelInsets2(-10, -20, -30, -40)) == viewport,
            "Negative insets must not expand the safe area");

        var fractional = new Rectangle(0, 0, 1500, 750);
        check(Workspace.CalculateSafeAreaBounds(fractional, client, 1500, 750,
            new PixelInsets2(1, 1, 1, 1)) == new Rectangle(2, 2, 1496, 746),
            "Fractional backbuffer insets must round outward");

        var sampler = new ControlInputSampler();
        var safeViewport = Workspace.CalculateSafeAreaBounds(retina, client, 2000, 1000, insets);
        var mouse = new MouseState(140, 160, 0, ButtonState.Pressed,
            ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);

        var frame = sampler.Sample(mouse, default, safeViewport, 2f, TimeSpan.Zero);

        check(frame.Size == new Size2(940, 420), "Safe area layout must respect DPI");
        check(frame.PhysicalViewport == safeViewport, "Input must retain the safe viewport");
        check(frame.SourceScale == 2f, "Input must retain the DPI scale");

        check(frame.Events.Any(e => e.Type == ControlInputEventType.PointerDown &&
            e.Position == new Vector2(50, 50)), "Mouse input must account for safe area origin and DPI");

        var touches = new TouchCollection(new[]
        {
            new TouchLocation(7, TouchLocationState.Pressed, new Vector2(240, 260)),
            new TouchLocation(8, TouchLocationState.Pressed, new Vector2(440, 460))
        });

        frame = sampler.Sample(mouse, default, touches, safeViewport, 2f, TimeSpan.Zero);

        check(frame.Events.Any(e => e.Type == ControlInputEventType.PointerDown &&
            e.PointerKind == ControlPointerKind.Touch && e.PointerId == 7 &&
            e.Position == new Vector2(100, 100)), "First touch must respect safe area and DPI");

        check(frame.Events.Any(e => e.Type == ControlInputEventType.PointerDown &&
            e.PointerKind == ControlPointerKind.Touch && e.PointerId == 8 &&
            e.Position == new Vector2(200, 200)), "Second touch must retain independent coordinates");

        frame = sampler.Sample(mouse, default, touches, safeViewport, 2f, TimeSpan.Zero, false);

        check(frame.Events.Any(e => e.Type == ControlInputEventType.Deactivate),
            "An inactive safe area must deactivate input");

        var movedViewport = new Rectangle(80, 100, 1800, 800);
        frame = sampler.Sample(mouse, default, movedViewport, 2f, TimeSpan.Zero);

        check(frame.Events.Any(e => e.Type == ControlInputEventType.PointerMove &&
            e.Position == new Vector2(30, 30)), "Changed safe area origins must update pointer coordinates");

        check(frame.Size == new Size2(900, 400), "Changed safe area dimensions must update logical size");
    }
}
