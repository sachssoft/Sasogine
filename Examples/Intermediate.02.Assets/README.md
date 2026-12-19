# Asset example

Two visible objects share a local texture asset. Both refresh their borrowed references on InstanceChanged. The application explicitly enables development reload unless --no-reload is supplied.

Run from the repository root:

```powershell
dotnet run --project .\Examples\Intermediate.02.Assets\02.AssetsGL.csproj
```

Edit the temporary PNG printed in the console while the example is running. Both objects should update after the file stabilizes. The example removes its temporary files on normal shutdown.

## Regression tests

```powershell
$shader = "$env:TEMP\sasogine-test.mgfxo"
mgfxc ".\Projects\UI\Drawing\Shaders\control_texture_batch.fx" $shader /Profile:OpenGL
dotnet run --project .\Examples\Intermediate.02.Assets\02.AssetsGL.csproj -- --self-test $shader
dotnet run --project .\Examples\Intermediate.02.Assets\02.AssetsGL.csproj -- --self-test --no-reload $shader
```

The optional compiled shader argument enables shader lifecycle checks. Tests cover direct and automatic replacement, invalid data, recovery, shared references, disposal, debounce, three bounded retries and disabled monitoring. A DesktopGL graphics context is required.

The shader test checks effect lifecycle, not visual shader output. The engine does not compile HLSL during reload. See [development asset reload](../../Projects/Basic/Assets/DevelopmentAssetReload.md) for ownership and cache limitations.
