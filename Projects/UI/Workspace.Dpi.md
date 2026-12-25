# Workspace DPI and automatic resizing

`Workspace.Dpi` is the physical pixel density used by the UI. It defaults to **96 DPI** (100%). `DpiScale` returns `Dpi / 96`; 144 DPI means 150%, 192 DPI means 200%. The host may assign the platform's reported DPI or its own UI setting. Resizing a window does not change this value.

```csharp
workspace.Dpi = 144;

// Update: sample physical device states once and pass the current physical viewport.
workspace.Update(inputSampler, mouse, keyboard, touches,
    graphicsDevice.Viewport.Bounds, elapsed, layout, isActive);

// Draw: viewport and scale are synchronized from the processed frame automatically.
workspace.Draw(drawContext);
```

The logical layout size is physical viewport size divided by DpiScale. A resized viewport invalidates layout; unchanged frames keep cached measurements. Fixed logical sizes stay fixed during window resizing. Star columns, wrapping, scrolling and popups use the newly available logical area. DPI changes raise cached PropertyChanged notifications and apply on the next processed frame. Input and drawing use the same captured DPI even when a UI callback changes Dpi during a frame.

Frames produced by ControlInputSampler.Sample and SampleReusable retain PhysicalViewport and SourceScale. Existing workspace.Update(sampledFrame, layout) calls therefore also use the workspace DPI and automatically convert recorded pointer coordinates exactly once. The recorded frame itself is not changed. Use Workspace.Dpi as the scale authority rather than calculating a scale from window dimensions.

Explicitly constructed ControlInputFrame values without viewport metadata remain the advanced logical-coordinate API. Their sizes/events are already logical; their draw context must still match those dimensions and its explicit scale. This preserves custom render passes and deterministic logical replays. The application owns fonts and render targets; DPI does not recreate the logical font or load resources each frame.

The four UI examples use the physical-viewport update path. LogoInspector supports --dpi 144 and --verify-resize; the latter checks actual window sizes and rendering at fixed and changed DPI. Zero-sized minimized viewports are skipped by the examples before updating or drawing.

## Native safe area

`Workspace.RespectSafeArea` optionally restricts the workspace to the safe
content area of the native game window. It defaults to `false` to preserve
existing application layouts.

Enable this feature by setting `Workspace.RespectSafeArea` to `true`.

The hosted workspace update obtains the current insets from `ISafeAreaService`,
converts native client coordinates into backbuffer coordinates and intersects
the resulting safe bounds with the requested viewport.

Layout, pointer input, overlays and drawing use the resulting workspace bounds.
DPI scaling remains independent of safe area restrictions.

The application can continue rendering gameplay across the entire backbuffer.
Only the workspace is restricted to the safe content area.

### Platform services

| Platform | Service | Implementation |
| --- | --- | --- |
| Android | AndroidSafeAreaService | System bars, display cutouts and system gestures |
| iOS | iOSSafeAreaService | Native UIKit view safe area |
| macOS | MacOsSafeAreaService | Native Cocoa content view safe area through SDL2 |
| Windows | DefaultSafeAreaService | Zero insets for ordinary client areas |
| Linux | DefaultSafeAreaService | Zero insets for ordinary client areas |

Native platform services are registered by the corresponding application
templates. Existing applications must register the appropriate service before
application services are locked.

Applications can provide their own `ISafeAreaService` implementation.

Insets use the same coordinate units as `GameWindow.ClientBounds`. They are
not necessarily physical display pixels or backbuffer pixels.

`TryGetInsets` returns `false` when native safe area information is unavailable.
The workspace then retains its requested viewport.

Android retrieves native insets asynchronously on the UI thread. Cached values
are refreshed periodically and invalidated when the client dimensions change.

iOS and macOS native queries require the native main thread.
The macOS implementation targets SDL2-based DesktopGL applications on macOS 11
or later.

Safe area restrictions are applied during hosted updates when no render target
is bound. Applications using custom render passes or manual input sampling
remain responsible for selecting the appropriate viewport.

### Validation status

Automated validation covers safe area geometry, asymmetric insets, independent
coordinate scaling, viewport intersection, DPI and simulated mouse and
multi-touch input.

Hosted DesktopGL GPU validation passes in both standard and half-pixel modes,
including dynamic insets, unavailable native values, empty safe areas,
offscreen rendering and graphics state restoration.

The UI validation suite passes 67 test groups with 4166 assertions,
including 23 safe area assertions.

Basic, Controls, Windows, Linux and macOS compile successfully for .NET 8,
.NET 9 and .NET 10. Android and iOS compile successfully for .NET 10.
Mobile .NET 8 and .NET 9 builds remain unverified due to local SDK and
workload compatibility limitations.

Native device behavior, coordinate conversion, display rotation, Retina scaling,
display cutouts, application templates and Native AOT compatibility require
additional platform-specific testing.

## Explicit layout updates

Call `Workspace.UpdateLayout()` after changing control properties outside
the regular workspace update when the new layout must be available immediately.

A successfully processed frame is required. The method retains the logical
size, viewport, DPI and layout context of that frame.

Pending layout work uses the existing layout engine and cached measurements.
Input sampling, input dispatch, frame bindings, posted actions, control updates
and tooltip timing are not repeated. Hover is refreshed during the next
regular frame.

The method must run on the workspace thread outside update and drawing.
