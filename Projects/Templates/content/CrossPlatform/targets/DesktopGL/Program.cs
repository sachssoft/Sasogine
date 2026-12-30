using Sachssoft.Engine;
using Sachssoft.Engine.Platform.MacOs;
using Sachssoft.Engine.Platform.Windows;
using Sachssoft.Engine.Platform.Linux;
using Sachssoft.Engine.Services.Platform;
using SASOGINE_ROOT_NAMESPACE;
using System;

var configuration = new GameConfiguration();
if (System.OperatingSystem.IsMacOS())
    configuration.Services.AddSingleton<ISafeAreaService>(new MacOsSafeAreaService());

if (System.OperatingSystem.IsWindows())
    configuration.Services.AddSingleton<ISystemLanguageService>(new WindowsSystemLanguageService());
else if (System.OperatingSystem.IsLinux())
    configuration.Services.AddSingleton<ISystemLanguageService>(new LinuxSystemLanguageService());
else if (System.OperatingSystem.IsMacOS())
    configuration.Services.AddSingleton<ISystemLanguageService>(new MacOsSystemLanguageService());

using var game = new SasogineTemplateApp(configuration, args);
game.Run();
