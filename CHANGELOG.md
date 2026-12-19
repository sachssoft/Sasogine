# Sachssoft Sasogine Changelog

All notable changes to this project will be documented in this file.

> This is an early alpha release. Not all planned features are implemented yet. APIs and features may change in future releases.

<small>

## Changelog Legend

| Tag | Description | Note |
|-|-|-|
| Feature | New feature or API | Adds new functionality |
| Change | Functional change | Changes behavior and may include breaking changes in Alpha and Beta versions |
| Improve | Improvement | Improves or refactors existing functionality and architecture. May include breaking changes in Alpha and Beta versions |
| Bug | Bug fix | Fixes errors or unexpected behavior |

> **Notice:** Breaking changes may occur only in Alpha and Beta versions.

### Project Groups

| Group | Scope |
|-|-|
| Basic | Core engine, graphics, assets, input and services |
| Templates | Project templates and generation |
| Toolkit | Editing and development toolkit |
| Controls | Native UI controls, styles and skins |
| Platforms | Platform-specific implementations |
| Misc | Other projects and repository-wide changes |

</small>


## [0.16.0-alpha] - 2026-12-19

### Basic
* [Improve] Localization supports XML dictionary parsing, generated resource-source factories and typed text and asset fallback integration.
* [Feature] Optional development-time reload of local textures and compiled shaders supports debounced file polling, bounded retries, shared instance notifications and recovery without discarding valid resources.
* [Feature] `IFrameBatch` provides a common submission contract for single- and multi-texture frame batches.
* [Feature] `ITextureRegion` supports rectangular, stretch, tiled, three- and nine-patch regions.
* [Change] Breaking change: ShapeBatch brushes are now `ShapePaint` and `Graphics.Paints`. Use `Pen.Paint`.
* [Bug] PackageContextService compiles and uses typed PackageChangedEventArgs.
* [Change] Definition metadata uses `DefinitionMemberAttribute` consistently across core assets and toolkit vector definitions instead of legacy component-model attributes.

### Templates
* [Change] All six templates share consistent source, platform target, solution and version settings.

### Controls
* [Feature] TextBlock supports horizontal AutoFitWidth compression. Generated button captions fit without wrapping.
* [Feature] Exclusive selector groups support arrow keys. SegmentedControl offers equal-size items and data templates.
* [Feature] Popup offers reusable anchored placement, viewport awareness and configurable dismissal.
* [Feature] TimePicker supports nullable time selection, validated text entry and an anchored popup.
* [Feature] PageIndicator is reusable and integrated into Carousel navigation.
* [Feature] RangeSlider supports constrained endpoints, keyboard and pointer input, and shared range configuration.
* [Feature] Named texture regions support local overrides, skin fallback, multi-atlas XML and pixel bounds.
* [Feature] Named solid and texture brushes support opacity, inline and named regions, and skin state references.
* [Feature] Compile-time style metadata and optional `StylePropertyAttribute` provide editor integration.
* [Feature] Inheritable font rendering modes include Default, Pixel, Smooth and Precise.
* [Feature] Border provides background, outline, padding and stretch alignment.
* [Feature] NineSliceRepeat tiles without scaling. Straight texture alpha complements the default premultiplied mode.
* [Feature] Text alignment, window title bars, close button visibility and skin-based shadows are configurable.
* [Feature] File and color dialog buttons are accessible. MessageBox offers a typed button factory and fallback icons.
* [Feature] Tree indentation and table header height are style properties.
* [Feature] Chart supports labeled reference lines, line patterns and shaded value bands.
* [Change] Layout containers require explicit styles and retain their existing spacing defaults.
* [Change] `ButtonBase` is abstract. Use `Button`. `ToggleButtonBase` has nullable IsChecked. RadioButton derives from SelectorButton.
* [Change] `Switch` and its skin key are now `ToggleSwitch`.
* [Change] Inspector boolean editors default to `ToggleSwitch` with optional `CheckBox` presentation via `BooleanEditorStyle`. `AddBoolean()` now returns `ToggleButton`.
* [Change] Range controls and WrapPanel use Orientation instead of Axis. OrientedRangeControl owns range orientation. ValueBar remains horizontal-only.
* [Change] NumericSpinner aliases are removed. Use Minimum, Maximum, Value and Increment.
* [Change] HeaderContentControl is abstract and shared by GroupBox and TabItem. Use HeaderContent instead of TabItem.Header.
* [Change] CanClose controls close button availability, ShowCloseButton controls visibility. IsCloseButtonEnabled is removed.
* [Change] Generated control metadata uses the dotted assembly namespace followed by `.Generated`.
* [Improve] Handwritten controls are unified. Generated metadata supports direct lookups and computed properties.
* [Improve] Typed references unify skins, Image.Region, the skin generator and manifest reading and writing.
* [Improve] Grid, StackPanel, TiledPanel and ToolBox layout properties expose minimum and unit metadata.
* [Bug] Alignment, range and separator style metadata is accurate. Registered and custom skin keys are retained.
* [Bug] Generated metadata files remain nested in the project explorer and survive builds.
* [Bug] Text editors align text, placeholders and carets, honor Unicode limits, undo, password setup and read-only Tab.
* [Bug] TextBox Cut preserves text without clipboard support. Hyperlink underline and hand cursor display correctly.
* [Bug] Lists, trees and tabs navigate and activate correctly around disabled items and empty selections.
* [Bug] Tabs retain styled selection, align captions and frame only the selected page.
* [Bug] ComboBox and DatePicker honor popup placement, owner lifetime, shortcuts and read-only date editing. Ordinary input routing avoids unnecessary focus-handler allocations.
* [Bug] DataTable remaps row selection and guards cell edits against source changes.
* [Bug] Range snapping, input increments, thumb dragging and RangeSlider thumb switching work consistently.
* [Bug] NumericSpinner retains style values, decimal precision and typed input, and respects read-only commits.
* [Bug] ValueTextBox retains styled values during normalization and guards numeric edit sessions.
* [Bug] Grid handles proportional allocation, fixed-cell measurement and placement. Splitter clicks retain sizing modes.
* [Bug] WrapPanel aligns the cross axis. ScrollViewer measures its viewport and handles wheel scrolling correctly.
* [Bug] Adaptive and virtual tiles share sizing, minimums, hidden bounds, extents and resize scroll anchoring.
* [Bug] Recycled presentations cancel obsolete interactions when their source indices change.
* [Bug] Canvas, CurveControl and RotationControl cancel unavailable edits. Canvas applies final pointer updates.
* [Bug] TimelineControl ignores repeated playback toggles and passes wheel input up at navigation limits.
* [Bug] SceneViewport discards outdated render targets and resolves fallback textures correctly.
* [Bug] Menus discard stale selections and submenus, handle keyboard navigation and avoid repeated command execution.
* [Bug] Inspector editors synchronize rejected or normalized writes and release removed field bindings.
* [Bug] Image and asset previews validate crops without draw-time mutations. Disposed preview textures refresh.
* [Bug] Chart uses cached geometry consistently and ignores inactive fixed bounds during automatic scaling.
* [Bug] Color picker fields synchronize and validate model and hexadecimal input.
* [Bug] AssetView validates geometry, pointer ownership and drag payloads after source changes.
* [Bug] ReferencePicker synchronizes sources, filters and empty IDs and prevents stale dialog selections.
* [Bug] RepeatButton validates timing and limits catch-up activations to 32 per frame after stalls.
* [Bug] Reopened file dialogs discard stale directory contents and navigation state.
* [Bug] VirtualJoystick resets output when its custom axis or inactive centering mode changes.
* [Bug] Spinner aligns within padded content and validates animation speed.
* [Bug] Carousel navigation works from an empty selection.

### Platforms
* [Bug] Windows clipboard reads and active-window ownership work correctly.

### Misc
* [Improve] Examples follow revised difficulty levels. Excluded Controls reference samples reside outside the library.
* [Improve] Controls gallery includes more examples, updated documentation and command-line page selection.
* [Bug] NuGet packages include the required README metadata.

## [0.15.0-alpha] - 2026-12-07

### Basic
* [Feature] Added optional immediate and depth-ordered rendering to `QuadBatchBase`, `FrameBatch`, and `OrthogonalTileBatch`, preserving deferred submission order by default.
* [Feature] Added optional global depth ordering and immediate rendering to `MultiFrameBatch`, retaining texture grouping by default.
* [Feature] Added optional text depth ordering and immediate rendering to `FontBatch`.
* [Feature] Added optional immediate and depth-ordered mesh rendering to `MeshBatch`, preserving submission order by default.
* [Feature] Added optional batching modes and shape depth ordering to `ShapeBatch`, preserving complete shape geometry and brush commands.
* [Feature] Added `IHttpService` for asynchronous HTTP communication and API requests.
* [Feature] Added `IDownloadService` for asynchronous file downloads with progress reporting and cancellation support.
* [Feature] Added a localization source generator that creates typed text and asset keys from `.xdlt` templates and validates `.xdl` translations.
* [Change] Updated MonoGame framework and runtime dependencies to `3.8.7-preview.1`.
* [Change] Removed `LocalizedValue`, `Localized`, and `LocalizationBinding` from the localization API.
* [Change] Deprecated the `Sachssoft.Engine.World` entity and stage APIs in favor of application-owned objects. The general engine object, component and tile APIs remain supported.
* [Improve] Added typed equality to `Coordinate2` to avoid boxing during tile drawing and grid collection lookups.
* [Improve] Reused a small Immediate-mode quad buffer to avoid discarding oversized GPU buffers after batch growth.
* [Bug] Restored font batch state after rendering failures so subsequent batches can start normally.
* [Bug] Fixed generated source-name collisions for same-named localization templates in separate namespaces.
* [Bug] Fixed nullable localization diagnostic locations and registered localization analyzer rules for warning-free builds.

### Templates
* [Feature] Added six project templates: Empty, Empty with Scene, Desktop, Editor Desktop, Crossplatform, and Mobile.
* [Feature] Extended project templates with configurable namespaces, target frameworks, graphics backends, and Sasogine version selection.
* [Improve] Added automatic template package version synchronization and simplified project generation for Visual Studio and .NET CLI.
* [Bug] Fixed missing camera factories in all project templates and early mobile platform condition evaluation.

### Toolkit
* [Feature] Added skew-aware selection transformation matrices and bounds fitting while preserving scale, rotation, and pivot.
* [Feature] Added the internal selection skew interaction helper with four directional handles, optional grid snapping, target coercion, and cancellation restoring the original transform.
* [Feature] Integrated optional skew handles into the selection transform layer, including shear-aware bounds, hit testing, resizing, and rotation pivots.
* [Feature] Added directional skew handle arrows and an optional viewport cursor symbol that follows the active shear axis.
* [Feature] Added affine skew support for vector paths, preserving circular and elliptical arc geometry across editing and serialization while transforming shared nodes once.
* [Feature] Added the tile drawing operation context, application-owned handler contract, extensible shape base, and deterministic brush density.
* [Feature] Added orthogonal grid coordinates and rasterized line, rectangle, circle, ellipse, triangle, and polygon drawing shapes.
* [Feature] Added the interactive tile drawing tool with freehand strokes, erasing, tile picking, transactional previews, and a shader-independent cursor.
* [Feature] Added bounded flood, boundary and whole-layer replacement fills with application-defined tile matching and optional diagonal connectivity.
* [Feature] Extended tile drawing brushes with adjustable footprints, spacing, scatter, falloff, repeating patterns, random tile alternatives, and two-axis symmetry.
* [Feature] Added rectangular tile selection, copyable stamps with layout rotation and flipping, and atomic overlap-safe area movement.
* [Feature] Added destination placement filters and optional transactional tile drawing integration with the existing undo and redo history service.
* [Improve] Added bilingual tile drawing integration documentation and graphics-free regression checks.
* [Bug] Fixed vector path serialization to persist segment types and endpoints and register circular arcs.

### Controls
* [Feature] Added per-workspace, per-texture sampler selection for sharp pixel artwork without changing other textures.
* [Bug] Fixed virtual joysticks staying deflected after release outside the control, touch cancellation, capture loss, or window focus loss. The stick and its output reset immediately.
* [Bug] Preserved rapid primary mouse presses and releases between frames on Windows when native mouse events are available, so fast joystick drags start at the original press position.
* [Bug] Migrated the Controls example to the current application configuration and shared font API.

### Platforms
* [Bug] Fixed WindowsDX12 compiler constants containing invalid line breaks.
* [Bug] Fixed iOS platform builds by implementing the native window handle and using the managed home-directory API.

### Misc
* [Feature] Added optional typed custom properties to engine objects and definitions, with independent runtime values and explicit script access permissions.
* [Feature] Added the optional language-independent scripting project with script source and binary payloads, engine registration, and isolated instance contracts.
* [Feature] Added script service orchestration, guarded custom property access, explicit application function registration, and optional source compilation for export.
* [Feature] Added an optional script component with multiple independent attachments, lifecycle callbacks, application events, and explicit scene execution permissions.
* [Feature] Added versioned script configuration serialization and per-attachment fault isolation with contextual diagnostics and explicit retry.
* [Improve] Updated the Sasogine branding with the Homotherium logo and embedded its icon in NuGet packages.
* [Improve] Added bilingual scripting integration documentation and interpreter-free regression checks.
* [Improve] Avoided timed callback argument allocations for script components whose host disables execution.
* [Bug] Fixed duplicate NuGet icon packing in the core package.

## [0.14.1-alpha] - 2026-11-12 (Boilerplate Reduction and Performance Optimization)

### Basic
* [Change] Renamed `FontAssetDefinition.WeightDefinition` and `StyleDefinition` to `Weight` and `Style` for improved API clarity and consistency.
* [Change] Replaced application factory overrides with `ConfigureApplication()` and pre-device graphics configuration.
* [Change] Made `MeshRenderer` internal and moved public mesh drawing to `RenderScope.DrawMesh()` to reduce rendering boilerplate.

### Controls
* [Feature] Added recycling item templates and virtual stack, tile, and adaptive tile panels for `ItemsControl`.
* [Feature] Added observable sources and templates to selectors, asset views, trees, tables, tabs, carousels, and menus.
* [Feature] Embedded all five bundled skins and added typed loading via `ControlSkin.LoadEmbedded()` to simplify skin setup.
* [Feature] Added automatic workspace skins, named registration, and cached runtime switching.
* [Feature] Embedded three Noto families and enabled default UI text without font setup.
* [Change] Replaced Controls font adapters with the shared `IFont` API and isolated FontStashSharp in the engine.
* [Change] Renamed `GridSplitter.Direction` to `GridSplitter.Orientation`.
* [Improve] Improved nullable string support, along with various minor fixes and improvements.
* [Improve] Isolated scrolling from workspace layout and reduced hover, hit-testing, and rendering traversal costs.
* [Improve] Carousel slides now move page visuals without rearranging page content every frame.
* [Improve] Reused font inheritance and text measurements to reduce layout spikes when opening dense pages.
* [Improve] Reduced host setup with workspace-owned input sampling, layout, and drawing.
* [Improve] Simplified `SceneViewport` with an owned render target, pixel mapping, and color picking.
* [Improve] Coalesced layout and visual invalidations and limited layout preparation to affected branches.
* [Bug] Fixed `Grid.Place()` ignoring the `columnSpan` parameter.
* [Bug] Fixed menu measurement, drawing, and access keys for entries without text.

## [0.14.0-alpha] - 2026-11-09

### Basic
* [Feature] Added XML localization tables and a managed translation-table asset with text and plural variants.
* [Feature] Added immutable `ProductInfo` with currency metadata, localized prices, and separate price components for custom font selection.
* [Feature] Added `CornerType` and corner-size overloads to `ShapeBatch` for filled and stroked rectangles, including brush, pen, and transformation support.
* [Feature] Added PackageContainer for versioned packages with application-defined identifiers, separate metadata streams, and per-entry Brotli compression.
* [Change] Changed `IProductInfo.Id` to `string` and `Price` to `decimal`. Pseudo-product factories now require currency metadata and culture. See `Docs/in_app_purchases.md` for migration guidance.
* [Change] Renamed `EdgeType` to `CornerType` and corrected `Below` to `Bevel`. Numeric values remain unchanged.
* [Improve] Extended `PseudoPurchaseService` with localized prices, a EUR/USD demo catalog, validated read-only catalog snapshots, and synchronized ownership checks.
* [Improve] Added an allocation-free geometry path for ordinary `ShapeBatch` rectangle outlines and reusable buffers for polygon strokes.
* [Bug] Localization falls back per missing text key and uses language-specific plural forms through the manager. Failed initial bindings no longer leave an event subscription behind.
* [Bug] Fixed reversed `LowTieredScore` and `HighTieredScore` thresholds and edits resetting or moving values to another tier. The edited value now stays in its selected tier.
* [Bug] Fixed `PseudoPurchaseService` accepting unknown product IDs and duplicate or invalid catalog entries.
* [Bug] Fixed overlapping `ShapeBatch` stroke geometry causing darker transparent joins and crossings and added finite-input checks and rollback after brush failures.
* [Bug] Fixed `ShapeBatch` ignoring the selected shader technique and rendering with the first technique instead.
* [Bug] Fixed overlapping shape-path corners, duplicate contour points, and invalid geometry parameters.

### Controls
* [Feature] Added visible glyph bounds measurement to FontFaceControlFont for aligning text from different font families.
* [Feature] Added templated ItemsControl with observable sources, item factories, interchangeable panels and editable Canvas items.
* [Feature] Added move, resize, independent scale, rotation and pivot gestures with affine drawing/input, exact nested clipping and scene composition.
* [Feature] Added JavaScript syntax highlighting, including module keywords and multiline template strings.
* [Change] Replaced redundant enums with shared engine types and moved `CurveInterpolation` to `Gameplay.Curves`. Public API types and some numeric values changed. Named style values remain compatible.
* [Improve] Standardized enum reuse: shared types belong in engine modules. Control-specific enums remain in Controls.
* [Bug] Fixed `ValueTextBox` overwriting numeric input during repeated updates. Decimal input accepts dot and comma separators without floating-point display artifacts.
* [Bug] Aligned text origins and rectangular drawing edges to device pixels while preserving fractional layout coordinates.

### Platforms
* [Bug] Isolated desktop keyboard events and Controls text subscriptions to prevent Android startup crashes when MonoGame lacks InputKeyEventArgs or GameWindow.TextInput.
* [Bug] Fixed Android platform compilation with the required window handle, application-context imports, display-density conversion, and version-aware clipboard access.

### Misc
* [Improve] Added missing `ReadCoordinate2`, `ReadCoordinate3`, `WriteCoordinate2`, and `WriteCoordinate3` methods for serialization.

## [0.13.0-alpha] - 2026-11-02

### Basic
* [Feature] Added generic `ValueChangingEventArgs<T>` and `ValueChangedEventArgs<T>` for value change notifications, with cancellation support before changes are applied.
* [Feature] Added support for registering cleanup actions in `DisposeManager`.
* [Feature] Added a scene transition system with timed and asynchronous transitions, including update and rendering support.
* [Feature] Added a lightweight request-response system for decoupled component communication with callback-based responses.
* [Feature] Added generic `GetService<T>()` and `TryGetService<T>()` methods to `GameApplicationBase`.
* [Feature] Added camera-free scene support to `SceneManager`.
* [Feature] Added `IPlatformCursorService` with standard and custom cursor support, visibility control, and a Windows implementation.
* [Feature] Added `IPlatformWindow` with capability detection, window state control, configurable titles, and close and resize permissions, including Windows and mobile implementations.
* [Feature] Introduced `IPlatformInitializable` for deferred platform service initialization after the game window becomes available.
* [Feature] Added `Lock()`, `ForEach<T>()`, and `ForEachOnce<T>()` to `GameServiceManager` for controlled service lifecycle execution and registration locking.
* [Feature] Added `IInputInteractionManager` for managing input interactions across different button types.
* [Feature] Added `IAxis` for non-generic access to `Axis<TAxis>` values.
* [Feature] Added optional definition cloning, settings copying, and reset support through `IDefinitionCloneable`, `IDefinitionSettingsCopyable`, `IDefinitionResettable`, and `DefinitionExtensions`, including `Try` methods.
* [Improve] Added automatic initialization of registered `IPlatformInitializable` services during application startup.
* [Improve] Extended all frame sets and tile frame sets with multiple texture pages, per-frame texture indices, and matching XML/JSON import, asset loading, and `MultiFrameBatch` support.
* [Improve] Unified service resolution in `GameServiceManager` and removed inconsistent interface validation.
* [Improve] Improved `DisposeManager` with thread-safe registration, duplicate resource detection, and aggregated disposal exceptions.
* [Improve] Enhanced `HistoryService` with undo/redo history access, change notifications, save-point tracking, and unsaved modification detection.
* [Bug] Fixed history trimming to preserve the correct undo order.
* [Bug] Fixed persistent scenes being loaded multiple times when reactivated.

### Toolkit
* [Improve] Added `SelectionTool.CanSelectLockedEntities`, disabled by default, to skip locked entities during pointer and area selection while preserving programmatic selection.
* [Improve] Updated `WindowsWindow` to support parameterless construction and deferred initialization.* [Improve] Added proportional resizing with Shift to preserve the original aspect ratio.
* [Bug] Fixed `SelectionTool` allowing transformations of locked entities, including in mixed selections.

### Controls
* [Feature] Introduced Sasogine Controls, a new UI system.

## [0.12.0-alpha] - 2026-10-21

### Basic
* [Feature] Introduced definition-inspector system.
* [Feature] Added color models for RGB, HSL, HSV, linear RGB, and OKLab.
* [Feature] Added color conversion and manipulation extensions for MonoGame colors.
* [Feature] Added `GetKey` and `TryGetKey` support for resolving registry keys from definitions.
* [Feature] Added asset store sections for organizing related assets.
* [Feature] Extended segment options for quad mesh generation.
* [Feature] Added `Brush` and `Pen` abstractions for fill and stroke rendering.
* [Feature] Added terrain snapping for course facilities with configurable snap pivot and rotation behavior.
* [Feature] Added terrain snap enter and leave handling.
* [Feature] Added the `Fallback` category for properties that provide fallback values when primary values or skin resources are unavailable.
* [Feature] Added texture region support to cursor rendering.
* [Feature] Added support for optional mesh layers, allowing additional geometry to be rendered independently while preserving the original mesh and existing APIs.
* [Feature] Added static factory methods to `QuadTransform`.
* [Feature] Introduced the `IShaderTextureRegion` interface for shaders supporting texture regions.
* [Feature] `FrameCounterGraph` for real-time frame rate monitoring, performance diagnostics, and FPS history visualization.
* [Change] Renamed `Path.IsPointInPolygon` to `Path.Contains` for a more consistent containment API.
* [Change] Reworked `ShapeBatch` for brush- and pen-based rendering.
* [Change] Renamed `AssetStore.CreateIntegratedAssets()` to `AssetStore.CreateAssets()`.
* [Change] Added coercion support for selection transformations.
* [Change] Replaced MonoGame `Rectangle` and `Point` with Sasogine's `PixelBounds2` and `Coordinate2` in texture cropping APIs.
* [Change] Renamed RandomUtil to Randomizer.
* [Change] Removed GameApplicationBase and AssetStore constructors from EmbeddedResourceSource to reduce coupling.
* [Change] Refactored the randomization system with new generators, curve-based distributions, expressions, stateful patterns, and Value, Perlin, Worley, and Fractal noise in 1D, 2D, and 3D.
* [Improve] Added DepthScale to ObliqueCamera2 to control preservation of local Z depth for depth testing.
* [Improve] Added missing `Path.Contains` overloads for point containment and hit testing, including support for transformed paths, polygon contours, holes, and nested contours.
* [Improve] Added a preparation hook to `AssetStore`.
* [Improve] Migrated definitions to the new strongly typed definition attributes.
* [Improve] Added missing units and unit groups.
* [Improve] Added `ToSize()` methods to `Box2`, `Box3`, `PixelBox2`, and `PixelBox3` for converting bounding boxes to their corresponding size structures.
* [Improve] Extended value units for temperature, area, volume, data size, and angular speed.
* [Improve] Added vector conversions to all inset types.
* [Improve] Extended sphere meshes with normals, tangents, bitangents, and texture coordinates.
* [Improve] Extended `Camera2` with configurable near and far clipping planes.
* [Improve] Added `Min`, `Max`, and `Clamp` to size types.
* [Improve] Added missing `KeyedFrameSetAsset` constructors accepting a texture asset reference and resource source.
* [Improve] Added polygon winding-aware terrain alignment.
* [Improve] Snapped facilities now follow terrain movement and rotation.
* [Improve] Extended `SwitchState` with a new `Cycling` state for time-controlled operation.
* [Improve] Added terrain tracking for snapped facilities.
* [Bug] Fixed incorrect alpha blending in `RenderScope` that caused bright outlines around certain textures.
* [Bug] Fixed incorrect depth rendering and object occlusion by enabling Depth24 depth buffering.
* [Bug] Fixed a race condition in asynchronous initialization by ensuring objects are initialized before dependent components can access them.

### Toolkit
* [Change] Added aspect-ratio-preserving resizing to the Selection Tool.
* [Change] Reworked Selection Tool callbacks to use the unified `SelectionTransformState` lifecycle.
* [Improve] Extended Selection Tool coercion for movement, resizing, rotation, and rotation pivots.
* [Improve] Added started, changed, completed, and cancelled transform states.
* [Bug] Fixed Selection Tool handles being displayed for disabled transformations.

### Misc
* [Feature] Added missing `Path` extensions for `FormatWriterBase` and `FormatReaderBase`.

## [0.11.0-alpha] - 2026-09-30 (Major Development Milestone â€” Large API and Architecture Overhaul)

### Basic
* [Feature] Introduced asset support for integer-indexed `IndexedFrameSet`, strongly typed `IndexedFrameSet<TEnum>`, and keyed `KeyedFrameSet` frame sets.
* [Feature] Added context-aware `Template<T, TContext>` support for runtime object creation.
* [Feature] Added context-aware shader creation using `ShaderAssetContext`.
* [Feature] Added texture asset references to indexed frame set constructors.
* [Feature] Added built-in language lookup by name, language code, and `CultureInfo` using `Language.Find` and `Language.TryGet`.
* [Feature] Added `AssemblyResource` utilities for locating and accessing embedded assembly resources.
* [Feature] Added generalized context-based engine object lifecycle management.
* [Feature] Added `ContextualReferencableCollection<T, TContext>`.
* [Feature] Introduced a cursor system for rendering components.
* [Feature] Introduced extended 2D camera support with oblique and axonometric projection types.
* [Feature] Added child component support in `ComponentBase`.
* [Feature] Added definition metadata attributes for display information and value units.
* [Feature] Introduced a value unit system with unit groups, conversion factors, and registry support.
* [Feature] Added file synchronization infrastructure with local resource source support and extensibility for additional source types.
* [Feature] Added unknown asset definition handling and definition transformation utilities.
* [Feature] Introduced strongly typed definition property metadata and value access using `DefinitionProperty<TDefinition, TValue>` and `DefinitionProperties`.
* [Feature] Added property validation, coercion, change notifications, and attribute metadata support for definition properties.
* [Feature] Added cached reflection-based definition property discovery and access as an optional fallback.
* [Feature] Added `Language.ToCulture()` overloads for default culture conversion, region-specific cultures, custom `NumberFormatInfo`, and combined region/number-format customization.
* [Change] Decoupled Sasogine from DesktopGL using `MonoGame.Framework.Native`.
* [Change] Changed the root namespace from `Sachssoft.Sasogine` to `Sachssoft.Engine`.
* [Change] Moved general timing and easing functionality to the common timing namespace.
* [Change] Separated frame set runtime types from the asset system by replacing `Texture2DAsset` references with `Texture2D`.
* [Change] Simplified shader and frame set asset creation with factory-based convenience constructors.
* [Change] Improved asset reference handling and runtime dependency resolution.
* [Change] Improved `EmbeddedResourceSource` resource lookup and error handling.
* [Change] Renamed `Easing` to `Curve` for global normalized distrubtion.
* [Change] Refactored rendering components into the common rendering namespace and removed the obsolete definition-based component architecture.
* [Change] Removed the definition-based `ResourceComponentBase<TDefinition>`.
* [Change] Updated `ResourceComponentBase` to inherit from `ComponentBase`.
* [Change] Reworked application initialization with customizable activator creation and renamed application assets to integrated assets.
* [Change] Extended game registries and activators with registry key support and definition creation.
* [Change] Reorganized and simplified engine namespaces by removing the `Common` namespace and relocating its APIs to their appropriate namespaces.
* [Change] Refactored asset and entity collections to use shared context-based lifecycle management.
* [Change] Redesigned asset and entity collection architecture around shared reference resolution and context-based lifecycle management.
* [Change] Redesigned `DefinitionRegistry` as `DefinitionObjectRegistry<TDefinition, TObject>` with explicit definition-to-runtime-object mapping, built-in registration, `Create`/`TryCreate`, improved validation, and AOT/trimming-friendly high-performance type lookup.
* [Change] Added `DynamicDefinitionObjectRegistry<TDefinition, TObject>` for dynamically managed registrations, including plugin and module scenarios.
* [Change] Updated asset and entity definition registries to use the shared definition-to-runtime-object registry architecture.
* [Change] Moved `AssetDefinitionRegistry` to the common assets namespace.
* [Change] Refactored `IndexedFrameSetAsset<TEnum>` into the non-generic `IndexedFrameSetAsset`, separating asset loading from application-specific enum types.
* [Change] Added integer-based `IndexedFrameSet` as the neutral runtime representation while retaining `IndexedFrameSet<TEnum>` for strongly typed enum-based access.
* [Change] Updated indexed frame set definitions to map imported frame names to numeric frame indices independently of application-specific enum types.
* [Change] Cleaned up the public API by removing unused, redundant, obsolete, or unintentionally exposed types and members.
* [Improve] Refactored `IEntry` to derive from `IEngineObject` and removed inconsistent or redundant members.
* [Improve] Added strongly typed enum-indexed frame set instance creation to `IndexedFrameSetAsset`.
* [Improve] Applied `Id` and `Class` from engine object definitions during construction instead of waiting for the first load or reload.
* [Improve] Added `Texture2DFlipMode` support and refactored quad generation to `QuadMesh<TVertex>`.
* [Improve] Refactored `MeshGenerator` to use generic mesh implementations for quad, polygon, cube, sphere, and skybox generation.
* [Improve] Extended asset resolving, synchronization, and resource handling architecture.
* [Improve] Improved definition binding and referencable collection infrastructure for shared runtime object resolution.
* [Improve] Extended rendering and mesh APIs with additional utilities and component improvements.
* [Improve] Added runtime and platform capability checks for safe reflection-based functionality.
* [Improve] Improved trimming and AOT compatibility through explicit definition property metadata without requiring reflection.
* [Improve] Extended arrange and sorting functionality for `EntityCollections`.
* [Improve] Extended `Path` with additional geometry utilities.
* [Improve] Added range operations and safe removal methods to collections.
* [Bug] Fixed several bugs revealed by stricter code guidelines, including issues with incorrect overrides, virtual members, and other API inconsistencies.

### Toolkit
* [Change] Flattened tool namespaces by consolidating selection and vector tools under the common components tool namespace.
* [Change] Extended `Object2InsertHandlerBuilder` with `WithMode()` for fixed and dynamically resolved insertion modes.
* [Change] Split the engine into `Basic`, `Documents`, and `Toolkit` projects.
* [Bug] Fixed incorrect initial selection bounds before the first vector shape edit.

### Misc
* [Change] Aligned document and serialization integration with Sasodoc under the shared `Sachssoft.Documents` namespace hierarchy.
* [Change] Moved Engine-specific document integration under `Sachssoft.Documents.Engine`.
* [Change] Separated platform and rendering backend projects.
* [Change] Updated dependent projects to use the backend-independent Sasogine core.
* [Improve] Strengthened API library guidelines by treating most warnings as errors, improving code stability and cleanliness, and completing XML documentation.
* [Improve] Improved consistency between Sasogine and Sasodoc APIs to simplify shared document and serialization code.

## [0.2.1-alpha] - 2026-09-17

### Basic
* [Feature] Added `MultilingualValue` for multi-language values with fallback support.
* [Change] Simplified asset definitions by removing the asset type parameter from `AssetDefinitionBase`.
* [Improve] Improved attributes across asset definitions for better editor and inspector integration.

### Misc
* [Change] Moved `DocumentFormatType` from Documents to the engine core.

## [0.2.0-alpha] - 2026-09-17

### Basic
* [Feature] Introduced trackable collections with read-only views and efficient change tracking.
* [Feature] Added definition binding.
* [Feature] Introduced referenceable collections with fast object resolution and automatic identifier tracking.
* [Feature] Added `TextureGrid` with `TextureGridAsset`.
* [Feature] Introduced `IGameActivator` and `GameActivator` for controlled engine object creation from registered definitions.
* [Feature] Introduced strongly typed `GameRegistryKey<TIdentifier>` keys for combining serialization names with runtime identifiers.
* [Feature] Introduced geometry utilities for sampling, segment projection, polygon operations, and rectangle paths.
* [Feature] Introduced `IExecutionContext` for providing target and execution-specific data to runtime operations.
* [Change] Refactored `IScriptEntity` to use `IExecutionContext` and added cancellation support for asynchronous execution.
* [Change] Extended `GameRegistry` with definition-based object creation and strongly typed registry support.
* [Change] Reworked `AssetStore` and added `CreateIntegratedAssets()` for providing integrated assets.
* [Change] Extended `AssetCollection` with read-only collection support, initialization from existing assets, and type-based asset lookup.
* [Change] Added explicit entity loading state and renamed `StatusChanged` to `IntegrityChanged`.
* [Change] Added `CancellationToken` support across all asynchronous loading APIs.
* [Change] Updated `Object2InsertTool` to insert and manage `IDefinition` instances instead of objects.
* [Change] Reworked frame set loading as resource importing and renamed `FrameSetLoader` to `FrameSetImporter`.
* [Change] Moved frame set importers to `Resources.Importers` and updated XML and JSON import support.
* [Change] Reworked selection interfaces to follow the new engine object/definition separation.
* [Change] Reworked localization to use language-based dictionaries and updated bindings to react to language changes.
* [Improve] Extended mesh generation with `MeshVertexData` and more flexible `IVertexType` creation.

### Toolkit
* [Feature] Added `VectorPathTool` for creating, editing, and transforming vector paths.
* [Feature] Introduced a new bridge between the selection and vector path tools.
* [Change] Reworked `Object2InsertTool` to use and manage `IDefinition` instances instead of runtime objects.

### Misc
* [Feature] Introduced serialization support and integrated the existing `Extension/Sasodoc` serialization functionality into Documents.
* [Feature] Added serialization support for toolkits.
* [Feature] Introduced new asset-stored markup.
* [Feature] Introduced `ISerializationGameActivator` and preconfigured serialization activators as a unified facade for serialization, deserialization, and engine object creation.
* [Change] Renamed the `Markup` project and namespace to `Documents`.
* [Change] Refactored `SerializationRegistry<TKey, TDefinition>` with type, key, and serialization-name lookup.
* [Change] Added name- and key-based deserialization while serialization handlers are resolved automatically from definition types.
* [Change] Consolidated extensions into partial `FormatReaderExtensions` and `FormatWriterExtensions` classes.
* [Change] Replaced the factory registry with the new game and serialization registry architecture.

## [0.1.7-alpha] - 2026-09-11

### Basic
* [Feature] Added `INotifyTransformChanged` for event-based transform lifecycle notifications.
* [Feature] Added `IReadOnlyAssetStore` for read-only asset lookup access.
* [Feature] Added direct asset management to `AssetStore` using asset identifiers.
* [Change] Renamed `INotifyTransformChanged` to `ITransformChangeObserver` to align its `OnTransform...` callback methods with the .NET observer pattern.
* [Improve] `AssetStore` now tracks `IEngineObjectIdentityChanged.IdChanged` and automatically updates asset lookup keys when an asset identifier changes.

## [0.1.6-alpha] - 2026-09-10

### Basic
* [Feature] Added configurable application-level debugging.
* [Feature] Added `INotifyTransformChanged` and transform state tracking.
* [Change] Removed the obsolete static `IGameApplication.Current` access and updated dependent APIs.
* [Improve] Improved application dependency handling and reduced global state.

## [0.1.5.1-alpha] - 2026-09-10 (Transform Improvements)

### Basic
* [Feature] Added common `ITransform2` and `ITransform3` transform sources and capability interfaces.
* [Change] Updated existing transform-related interfaces to use the new common transform capabilities.

## [0.1.5-alpha] - 2026-09-09

### Basic
* [Feature] Added read-only 2D transform interfaces for move, resize, rotation, pivot, scale, and skew capabilities.
* [Feature] Added the missing generic `IReference<T>` interface for strongly typed engine object references.
* [Feature] Introduced the new `Graphics.Colors` namespace with `NormalizedColor` and color conversion utilities.
* [Improve] Updated `Reference<T>` and `ObservableReference<T>` to implement `IReference<T>`.

### Toolkit
* [Change] Remove the `protected` modifier from the `Interactions` property in `ToolBase`.

## [0.1.4.1-alpha] - 2026-09-08 (Hotfix)

### Basic
* [Feature] Added missing mutable and read-only asset collections with resolver, MVVM, and reactive support.
* [Improve] Extended `Reference.Resolve` and `ObservableReference.Resolve` with direct `IEngineObjectResolver` support while retaining resolver provider support.

## [0.1.4-alpha] - 2026-09-08

### Basic
* [Feature] Introduced `ObservableReference` for hot reload, live asset changes, and MVVM or similar reactive patterns.
* [Improve] Extended entity collections with resolver and MVVM support, similar to asset collections.
* [Improve] Added `IEngineReferenceable` support to `IEntity` for resolution by identifier and class.
* [Improve] Removed the `sealed` modifier from `PackageContextService`.
* [Improve] Made `Reference.Resolve` virtual to support custom reference resolution behavior.
* [Improve] Refined the text and font system with improved font resources, font options, glyph layout types, and backend font handling.
* [Improve] Improved `FontAsset` loading and runtime font resource handling.

## [0.1.3-alpha] - 2026-09-07

### Basic
* [Feature] Introduced initializable entities with initialization and deinitialization lifecycle support.
* [Change] Refactored entity collections to support typed initialization contexts and automatic entity lifecycle management.
* [Change] Removed the unused `IEntityCollectionProvider` interface.
* [Improve] Improved `AssetBase` lifecycle and error handling with extensible event hooks.
* [Improve] Added optional `id` and `class` parameters to all asset constructors for easier asset creation.
* [Improve] Added `PackageChanging` event to `PackageContextService`.

## [0.1.2-alpha] - 2026-09-06

### Basic
* [Feature] Introduced `Vector2Extensions` and `Vector3Extensions` for convenient conversions to Sasogine point and size types.
* [Change] Continued the API improvements introduced in `0.1.1-alpha`.
* [Change] Updated geometry APIs to use appropriate point and vector types.
* [Improve] Improved `Point2` and `Point3` interoperability with `Vector2` and `Vector3`.
* [Improve] Added `Point2` support to geometry sampling and path utilities.

### Toolkit
* [Improve] Updated and optimized the Toolkit for compatibility with the latest Sasogine API changes.

## [0.1.1-alpha] - 2026-09-05

### Basic
* [Feature] Enhanced `EntityCollection` with generic type support.
* [Change] Corrected API types, for example by replacing `Vector2` with `Point2` for position values.

## [0.1.0-alpha] - 2026-09-04

### Basic
* [Feature] Added `ThreadSafeLazy<T>` for thread-safe lazy initialization.
* [Feature] Introduced `ComponentBase` with support for reusable component services.
* [Feature] Added `IComponentService` for reusable services managed by components.
* [Feature] Introduced `Point2`, `Point3`, `PixelPoint2`, and `PixelPoint3` as framework-independent point types, reducing dependency on MonoGame's `Point`.
* [Feature] Added `ICursorState` with camera-aware cursor handling for services and tools.
* [Feature] Added composable transform definition interfaces, including `ITransformMovable2Definition` and `ITransformRotatable2Definition`.
* [Change] Updated `IInteraction.Update` with `SceneUpdateContext` for component service integration.
* [Change] Reworked the input interaction system with `SceneUpdateContext` updates and a new interaction listener.
* [Change] Renamed `AxisInput<TAxis>` to `Axis<TAxis>`.
* [Change] Moved scheduling utilities from Features to `Common.Schedule` and updated scheduling operations to use `GameTime` and `SceneUpdateContext`.
* [Change] Refactored engine object lifecycle, asset loading, and game contexts.
* [Change] Updated `Path` to use `Box2` for polygon and path bounds.
* [Change] Removed `BoundingBox2D` and replaced it with `Box2` and `Bounds2`.
* [Improve] Improved geometry utilities and shape path generation.
* [Improve] Improved input handling with boxing-free enum conversion and reduced LINQ usage in performance-critical paths.
* [Improve] Refactored input state wrappers, mouse/touch handling, shortcuts, and vibration support.
* [Improve] Enhanced `ValueBuffer<T>` with operators and value conversions.
* [Improve] Optimized `DirectLazy<T>` for lightweight lazy initialization.
* [Improve] Hardened `DisposeManager` with safer resource registration and reverse-order disposal.
* [Improve] Refined `CulturedValue<T>` with optimized immutable modifications, fallback support, and reliable culture-specific lookup.
* [Improve] Updated `EngineObjectBase` with safer idempotent freezing.
* [Improve] Optimized `EngineObjectManager` with indexed ID lookup and safer registration handling.
* [Improve] Improved geometry shape path generation and rounding.
* [Improve] Strengthened `IdentifierFactory` with reliable identifier validation and creation.
* [Improve] Refined common utilities with small fixes, optimizations, and corrections.
* [Improve] Extended `VectorExtension` with additional vector operations and corrected projection calculations.
* [Improve] Expanded `VectorMath` with optimized line and segment geometry utilities.
* [Improve] Unified component services under `IComponentService` and introduced `IUpdatableComponentService` for services participating in the update cycle.
* [Improve] Various minor improvements and optimizations across the codebase.
* [Improve] Added `ISize2Definition` and `ISize3Definition` to provide shared size properties and avoid ambiguous interface member inheritance.
* [Improve] Improved diagnostics and performance monitoring.
* [Improve] Improved gameplay utilities, participant states, tiered scoring, difficulty, movement, and rotation direction definitions.
* [Improve] Expanded vector and geometry path utilities.
* [Improve] Improved shape path generation and geometry calculations.
* [Bug] Fixed rectangle corner rounding calculations.
* [Bug] Corrected scene viewport offsets.
* [Bug] Fixed asset loading state handling.
* [Bug] Prevented unsafe normalization of near-zero vectors.

### Toolkit
* [Feature] Added `SelectionTool` for selecting and transforming objects.
* [Feature] Added `ObjectInsertTool` for creating and placing objects.
* [Feature] Introduced `ToolContext` and `ToolInteractions` for shared tool state and standardized interaction mappings.
* [Improve] Refactored `ToolComponentBase` to use shared component services and unified tool interaction and cursor handling.
* [Improve] Updated selection definition interfaces to inherit from their corresponding transform definition interfaces, such as `ISelectionMovable2Definition : ITransformMovable2Definition`.

### Misc
* [Feature] Established a dedicated build project for source generators and compile-time analyzers.

## [0.0.5.1-alpha] - 2026-08-31

### Basic
* [Improve] Implemented the non-generic `IList` interface for all mutable collections.
* [Improve] Changed `EngineObjectCollection<T>` from `ICollection<T>` to `IList<T>`.
* [Improve] Marked the legacy asset loading methods in `AssetStore` as obsolete.
* [Bug] Fixed several minor bugs.

### Toolkit
* [Feature] Added support for the skew transform interface in selection tools.

## [0.0.5-alpha] - 2026-08-30

### Basic
* [Feature] Added missing enum-based `IndexedFrameSet`.
* [Feature] Added `Command` and generic `Command<T>` implementations with execution conditions and `CanExecuteChanged` notifications.
* [Change] Removed incorrect rendering properties.
* [Change] Removed legacy Texture Atlas System.
* [Change] Removed `abstract` from `Mesh<TVertex>` and changed constructors from `protected` to `public`.
* [Change] Refactored dimension-dependent types into explicit 2D and 3D variants.
* [Improve] Added constructors to `BasicShader`, including an overload that accepts a `GraphicsDevice`.
* [Improve] Extended `Size` and `PixelSize` with additional arithmetic operators and immutable methods.
* [Bug] Fixed `DiffuseMaterial.Apply()` not applying the shader.
* [Bug] Fixed multiple actions registered for the same input combination being overwritten.

### Toolkit
* [Improve] Extended `ISelectionTarget` with new `ISelectionTarget2D` and `ISelectionTarget3D` interfaces.
* [Improve] Refactored selection capability interfaces (`ISelectionMovable`, `ISelectionResizable`, `ISelectionRotatable`) into separate 2D and 3D variants.

### Misc
* [Feature] Introduced markup support for Sasogine.
* [Feature] Added support for loading `IndexedFrameSet` and `KeyedFrameSet`.

## [0.0.4.1-alpha] - 2026-08-28

### Basic
* [Feature] Introduced gameplay capability interfaces.
* [Feature] Added gameplay capabilities for movement, rotation, and enable state.

### Toolkit
* [Feature] Introduced Selection Tool content interfaces and added selection, locking, movement, rotation, scaling, and resizing support.

## [0.0.4-alpha] - 2026-08-25

### Basic
* [Feature] Introduced the geometry batch `ShapeBatch` for efficient rendering of shapes with fewer draw calls.
* [Feature] Added geometry samplers for Catmull-Rom, B-Spline, and Hermite curves.
* [Feature] Added a polygon mesh generator to `MeshGenerator`.
* [Change] Made `Path` immutable and optimized it for geometry caching.
* [Improve] Implemented change consumption support for `ValueBuffer<T>`
* [Improve] Extended the constructors of `Box`, `PixelBox` and `Size`.
* [Improve] Added 32-bit index support to `Mesh<TVertex>`.
* [Improve] Improved path processing and geometry caching.
* [Improve] Improved path tools for multi-polygon paths.

### Toolkit
* [Feature] Introduced a new Tool System based on `ToolComponentBase` for managing interactive editor tools and their lifecycle.

### Misc
* [Feature] Implemented polygon triangulation through a backend interface using `LibTessDotNet`.
* [Feature] Implemented polygon clipping, offsetting and simplification through backend interfaces using `Clipper2`.
* [Feature] Implemented polygon transformation through a backend interface.

## [0.0.3.1-alpha] - 2026-08-21

### Toolkit
* [Feature] Added `InteractionFlags` for exposing interaction states to tool components.

## [0.0.3-alpha] - 2026-07-28

### Basic
* [Feature] Added scene runtime settings for game modes and options, such as enabling debug features.
* [Feature] Added `Vector3` conversion support to `Coordinate2`.
* [Feature] Added `IPlatformFileStore` service for platform-specific resource source handling.
* [Feature] Introduced a new lightweight material system.
* [Feature] Expanded CameraExtensions with world-space calculations.
* [Feature] Added specialized texture frame set support for tile-based rendering.
* [Feature] Introduced `IMatrixProvider` interface and added `QuadTransform` and `TileTransform` implementations for flexible rendering transformations.
* [Feature] Introduced an efficient batch rendering system with support for tile-based rendering.
* [Feature] Introduced the Tile World System.
* [Feature] Added GPU mesh rendering support with `IMesh` and `MeshRenderer`.
* [Feature] Introduced mesh generator utilities for creating reusable GPU meshes.
* [Change] Replaced scene-level shader management with default materials. Shader handling is now moved to the material layer.
* [Change] Renamed `IPlatformModifier` to `IPlatformKeyModifiers` and clarified platform-specific keyboard modifier handling.
* [Change] Refactored and cleaned up namespaces.
* [Change] Replaced the Primitive System with the new GPU-based Mesh rendering system.
* [Change] Texture Atlas System marked obsolete. Replaced by the Frame Set System in the next release.
* [Improve] Extended `Coordinate2` with additional `Vector2` conversion overloads.
* [Bug] Fixed missing `IShaderTransform` implementation in `ShaderBase`, required for automatic default camera assignment in primitives.

## [0.0.2-alpha] - 2026-07-18

### Basic
* [Feature] Added `Viewport` and `RenderSize` properties to `ViewportCursorService`.
* [Feature] Added `Service` to `GameConfiguration`.
* [Feature] Added `ToBox` methods to `Bounds` and `PixelBounds`.
* [Feature] Added `ToBounds` methods to `Box` and `PixelBox`.
* [Feature] Added constructors with a uniform parameter to `Size` and `PixelSize`.
* [Change] Renamed `EffectAdapter` to `Shader` for future graphics backend independence.
* [Change] Removed several unused and unstable classes.
* [Change] Refactored `PackageContextService` change event handling.
* [Improve] Improved Camera System architecture and transformation handling.
* [Improve] Improved instance creation by using a single `GameConfiguration` parameter for better access.
* [Improve] Improved Scene System architecture and added missing summaries.
* [Improve] Improved shader transformation handling by separating camera and object transforms.
* [Improve] Extended and improved the `Coordinate2` structure.
* [Bug] Fixed scene manager creation order by creating it after settings initialization.
* [Bug] Fixed undefined asset definitions during asset construction.
* [Bug] Fixed incorrect world transformation handling.
* [Bug] Fixed rendering inconsistencies caused by mixed camera and object transformations.

## [0.0.1-alpha] - 2026-07-14

### Basic
* [Feature] Initial alpha release
* [Feature] Initial Sasogine engine framework release

