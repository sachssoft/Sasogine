#if ANDROID
using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Xna.Framework;
using Sachssoft.Engine;
using Sachssoft.Engine.Platform.Android;
using Sachssoft.Engine.Services.Platform;

namespace SASOGINE_ROOT_NAMESPACE;

/// <summary>Android entry activity for the Sasogine game.</summary>
[Activity(Label = "SasogineTemplate", MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.KeyboardHidden)]
public sealed class MainActivity : AndroidGameActivity
{
    private SasogineTemplateApp? _game;

    /// <inheritdoc />
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        var configuration = new GameConfiguration();
        configuration.Services.AddSingleton<ISafeAreaService>(new AndroidSafeAreaService());
        configuration.Services.AddSingleton<ISystemLanguageService>(new AndroidSystemLanguageService());
        _game = new SasogineTemplateApp(configuration);
        SetContentView((View)_game.Services.GetService(typeof(View))!);
        _game.Run();
    }
}
#endif
