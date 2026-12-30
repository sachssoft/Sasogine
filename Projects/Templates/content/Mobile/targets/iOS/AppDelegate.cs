#if IOS
using Foundation;
using UIKit;
using Sachssoft.Engine;
using Sachssoft.Engine.Platform.iOS;
using Sachssoft.Engine.Services.Platform;

namespace SASOGINE_ROOT_NAMESPACE;

/// <summary>iOS application delegate for the Sasogine game.</summary>
[Register("AppDelegate")]
public sealed class AppDelegate : UIApplicationDelegate
{
    private SasogineTemplateApp? _game;

    /// <inheritdoc />
    public override bool FinishedLaunching(UIApplication application, NSDictionary launchOptions)
    {
        var configuration = new GameConfiguration();
        configuration.Services.AddSingleton<ISafeAreaService>(new iOSSafeAreaService());
        configuration.Services.AddSingleton<ISystemLanguageService>(new iOSSystemLanguageService());
        _game = new SasogineTemplateApp(configuration);
        _game.Run();
        return true;
    }
}
#endif
