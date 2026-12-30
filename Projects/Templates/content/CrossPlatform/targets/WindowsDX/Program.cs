using Sachssoft.Engine;
using Sachssoft.Engine.Platform.Windows;
using Sachssoft.Engine.Services.Platform;
using SASOGINE_ROOT_NAMESPACE;
using System;

var configuration = new GameConfiguration();
configuration.Services.AddSingleton<ISystemLanguageService>(new WindowsSystemLanguageService());

using var game = new SasogineTemplateApp(configuration, args);
game.Run();
