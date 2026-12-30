using LocalizationRuntime;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Sachssoft.Engine;
using Sachssoft.Engine.Assets;
using Sachssoft.Engine.Assets.Data;
using Sachssoft.Engine.Resources.Localization;
using Sachssoft.Engine.Resources.Sources;
using Sachssoft.Engine.Services.Platform;
using System.Globalization;
using System.Text;

VerifySystemLanguageService();

if (args.Contains("--service-registration", StringComparer.Ordinal))
{
    VerifyServiceRegistration();
    Console.WriteLine("System language service registration checks passed.");
    return;
}

using var application = new ProbeApplication();
var english = new AssetStore(application);
var german = new AssetStore(application);
var manager = new LocalizationManager();

var englishGame = ReadEmbedded("Game.xdlt");
var germanGame = ReadEmbedded("Game.de.xdl");
var extra = ReadXml("""<dictionary name="Editor" language="en"><item name="editor.quit">Quit</item></dictionary>""");
manager.Add(new LanguageEntry(Languages.English, englishGame, english), extra);
manager.Add(new LanguageEntry(Languages.German, germanGame, german));

try
{
    manager.Add(new LanguageEntry(Languages.English, englishGame, english), englishGame);
    throw new InvalidOperationException("Duplicate localization keys were accepted.");
}
catch (InvalidDataException)
{
    Require(manager.Entries.Count == 2, "A failed merge changed the registered dictionaries.");
}

var englishLogo = new LocalizedDictionaryAsset(GameIds.Menu.Logo,
    manager.GetSource(Languages.English, GameKeys.Menu.MenuLogo, GameKeysResourceSources.Resolve));
var germanLogo = new LocalizedDictionaryAsset(GameIds.Menu.Logo,
    manager.GetSource(Languages.German, GameKeys.Menu.MenuLogo, GameKeysResourceSources.Resolve));
english.Add(englishLogo);
german.Add(germanLogo);
manager.AddAsset(english, new LocalizedDictionaryAsset(GameIds.Menu.Banner, GameKeys.Menu.MenuBanner.Fallback),
    GameKeys.Menu.MenuBanner, GameKeysResourceSources.Resolve);
int changes = 0;
manager.LanguageChanged += (_, _) => changes++;
Require(manager.GetValue(GameIds.Menu.Title) == "Play {0}", "Template text was unavailable at runtime.");
using (var embedded = manager.GetSource(GameKeys.Menu.MenuEmbedded, GameKeysResourceSources.Resolve).GetStream())
{
    Require(LocalizedDictionary.ReadXml(embedded).GetValue(GameIds.Menu.Title) == "{0} spielen",
        "The generated embedded resource factory opened the wrong assembly.");
}

manager.CurrentLanguage = Languages.German;
Require(manager.GetValue(GameKeys.Menu.MenuTitle) == "{0} spielen", "German text was unavailable.");
Require(manager.GetValue("editor.quit") == "Quit", "The second dictionary did not supply fallback text.");
Require(manager.GetValue(new LocalizedTextEntry("missing", "invariant")) == "invariant", "Invariant fallback failed.");
Require(germanLogo.LoaderSource is LocalFileSource { FilePath: "deutsch.png" }, "Generated resource factory selected the wrong source.");
Require(manager.TryGetAsset<LocalizedDictionaryAsset>(GameIds.Menu.Logo, out var selected) &&
    ReferenceEquals(germanLogo, selected), "Language switch did not select the German asset.");
Require(manager.TryGetAsset<LocalizedDictionaryAsset>(GameIds.Menu.Banner, out var banner) &&
    banner.LoaderSource is LocalFileSource { FilePath: "banner.png" }, "Missing German asset did not fall back per key.");
manager.ResetLanguage();
Require(manager.TryGetAsset<LocalizedDictionaryAsset>(GameIds.Menu.Logo, out selected) &&
    ReferenceEquals(englishLogo, selected), "Language reset failed to reuse the registered asset.");
Require(englishLogo.LoaderSource is LocalFileSource { FilePath: "english.png" } && changes == 2, "Language transition state was incorrect.");
Require(manager.GetSource(new LocalizedAssetEntry("missing", new LocalFileSource("invariant.png")),
    GameKeysResourceSources.Resolve) is LocalFileSource { FilePath: "invariant.png" }, "Invariant asset fallback failed.");

if (args.Contains("--asset-lifecycle", StringComparer.Ordinal))
    VerifyAssetLifecycle(application);

Console.WriteLine("Localization runtime checks passed.");

// Verifies the default system language service without relying on the host language.
static void VerifySystemLanguageService()
{
    CultureInfo original = CultureInfo.CurrentUICulture;
    CultureInfo formattingCulture = CultureInfo.CurrentCulture;
    var service = new DefaultSystemLanguageService();

    try
    {
        foreach (string name in new[] { "de-DE", "en-US", "ru-RU" })
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(name);
            var cultures = service.GetPreferredCultures();

            Require(cultures.Count == 1, "Unexpected preferred culture count.");
            Require(cultures[0].Name == name, "Regional culture information was lost.");
            Require(CultureInfo.CurrentUICulture.Name == name, "The service changed the UI culture.");
            Require(CultureInfo.CurrentCulture.Equals(formattingCulture), "The service changed the formatting culture.");
        }

        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        Require(service.GetPreferredCultures().Count == 0, "Invariant culture was reported as a preferred language.");
    }
    finally
    {
        CultureInfo.CurrentUICulture = original;
    }
}

static void VerifyServiceRegistration()
{
    using (var application = new ProbeApplication())
    {
        application.RunOneFrame();

        Require(application.GetService<ISystemLanguageService>() is DefaultSystemLanguageService,
            "The default system language service was not registered.");
    }

    var configuration = new GameConfiguration();
    var custom = new ProbeSystemLanguageService();
    configuration.Services.AddSingleton<ISystemLanguageService>(custom);

    using (var application = new ProbeApplication(configuration))
    {
        application.RunOneFrame();

        var service = application.GetService<ISystemLanguageService>();
        Require(ReferenceEquals(service, custom), "The custom language service was replaced.");

        var cultures = custom.GetPreferredCultures();
        Require(cultures.Count == 2 && cultures[0].Name == "ru-RU" && cultures[1].Name == "de-DE",
            "Preferred culture order was not preserved.");
    }
}

static void VerifyAssetLifecycle(ProbeApplication application)
{
    var graphics = (IGraphicsDeviceManager)(application.Services.GetService(typeof(GraphicsDeviceManager))
        ?? throw new InvalidOperationException("The graphics device manager is missing."));
    graphics.CreateDevice();
    var store = new AssetStore(application);
    store.Initialize(new ApplicationContext(application));
    var source = new CountingSource(GameKeysResourceSources.Resolve("embedded", null, "Game.de.xdl"));
    var asset = new LocalizedDictionaryAsset("editor.translation", source);
    store.AddAndLoad(asset);
    var dictionary = asset.Instance;
    var manager = new LocalizationManager();
    manager.Add(new LanguageEntry(Languages.German, dictionary, store));
    manager.CurrentLanguage = Languages.German;
    Require(manager.GetValue(GameIds.Menu.Title) == "{0} spielen" && ReferenceEquals(dictionary, asset.Instance) &&
        source.OpenCount == 1, "The registered language did not reuse the loaded dictionary.");
    store.UnloadAll();
    Require(!asset.HasInstance, "The store did not release its dictionary instance.");
    store.Clear();
}

static LocalizedDictionary ReadEmbedded(string name)
{
    using var stream = typeof(ProbeApplication).Assembly.GetManifestResourceStream(name)
        ?? throw new InvalidOperationException($"Missing embedded fixture '{name}'.");
    return LocalizedDictionary.ReadXml(stream);
}

static LocalizedDictionary ReadXml(string xml)
{
    using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
    return LocalizedDictionary.ReadXml(stream);
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
