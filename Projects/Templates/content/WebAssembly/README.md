# SasogineTemplate

Experimental WebAssembly game using MonoGame WebGL2. Requires .NET 10, the wasm-tools workload and a WebGL 2 browser.

Install the workload with `dotnet workload install wasm-tools`.

Run the browser target using `dotnet run --project targets/WebAssembly/SasogineTemplate.WebAssembly.csproj`.

Shared game code is in `src/`. The executable browser target is in `targets/WebAssembly/`. Browser-native services beyond the existing engine baseline are not yet guaranteed. The current Sasogine package version must contain the WebAssembly platform package.
