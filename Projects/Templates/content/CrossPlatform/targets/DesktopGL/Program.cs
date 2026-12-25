using Sachssoft.Engine;
using Sachssoft.Engine.Platform.MacOs;
using Sachssoft.Engine.Services.Platform;
using SASOGINE_ROOT_NAMESPACE;
using System;

var configuration = new GameConfiguration();
if (System.OperatingSystem.IsMacOS())
    configuration.Services.AddSingleton<ISafeAreaService>(new MacOsSafeAreaService());

using var game = new SasogineTemplateApp(configuration, args);
game.Run();
