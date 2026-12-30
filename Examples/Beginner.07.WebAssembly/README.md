# Experimental WebAssembly example

Requires the .NET 10 SDK, its wasm-tools workload and a browser with WebGL 2 support.

From the repository root:

```powershell
dotnet workload install wasm-tools
dotnet build Examples/Beginner.07.WebAssembly/07.WebAssembly.csproj
dotnet run --project Examples/Beginner.07.WebAssembly/07.WebAssembly.csproj
```

Open the URL reported by the development host. The game must start, display the native Controls and render a rotating orange triangle on a cornflower-blue background. Toggle the checkbox, move the speed slider and reset the angle. Confirm no startup errors in the browser developer console.

To test publication, run `dotnet publish Examples/Beginner.07.WebAssembly/07.WebAssembly.csproj -c Release` and serve the published static web assets over HTTP(S).

The example uses MonoGame's browser runtime and existing Sasogine application and scene lifecycle. WebAssembly support is experimental. Browser storage, additional platform services, audio and specialized rendering require further validation. The sample exercises a subset of Controls and input functionality. See #164 for service extensions. Do not treat this example as evidence of feature parity.
