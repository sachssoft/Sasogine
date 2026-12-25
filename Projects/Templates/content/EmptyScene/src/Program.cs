using Sachssoft.Engine;
#if SASOGINE_DESKTOPGL
using Sachssoft.Engine.Platform.MacOs;
using Sachssoft.Engine.Services.Platform;
#endif
using SASOGINE_ROOT_NAMESPACE;
using System;

var configuration = new GameConfiguration();

#if SASOGINE_DESKTOPGL
if (OperatingSystem.IsMacOS())
    configuration.Services.AddSingleton<ISafeAreaService>(new MacOsSafeAreaService());
#endif

using var game = new SasogineTemplateApp(configuration, args);
game.Run();
