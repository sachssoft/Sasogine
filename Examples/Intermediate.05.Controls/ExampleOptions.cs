namespace Sachssoft.Engine.Controls.Examples;

/// <summary>Stores the command-line options for the gallery.</summary>
internal sealed class ExampleOptions
{
    /// <summary>Creates the resolved gallery options.</summary>
    /// <param name="fontPath">The font path.</param>
    /// <param name="snapshotPath">The optional screenshot path.</param>
    /// <param name="pageIndex">The selected page index.</param>
    /// <param name="skinId">The selected skin identifier.</param>
    private ExampleOptions(string fontPath, string? snapshotPath, int pageIndex, string skinId)
    {
        FontPath = fontPath;
        SnapshotPath = snapshotPath;
        PageIndex = pageIndex;
        SkinId = skinId;
    }

    /// <summary>Gets the font path.</summary>
    internal string FontPath { get; }
    /// <summary>Gets the optional screenshot path.</summary>
    internal string? SnapshotPath { get; }
    /// <summary>Gets the selected page index.</summary>
    internal int PageIndex { get; }
    /// <summary>Gets the selected skin identifier.</summary>
    internal string SkinId { get; }

    /// <summary>Parses and resolves the command-line options.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The resolved options.</returns>
    internal static ExampleOptions Parse(string[] args)
    {
        string? font = null, snapshot = null;
        int page = 0;
        string skin = "dark";
        for (int i = 0; i < args.Length; i++)
        {
            string option = args[i];
            if (option is not ("--font" or "--snapshot" or "--page" or "--skin"))
                throw new ArgumentException($"Unknown option '{option}'. Use --help.");
            if (++i == args.Length)
                throw new ArgumentException($"Missing path for {option}.");
            if (option == "--font")
                font = Path.GetFullPath(args[i]);
            else if (option == "--snapshot")
                snapshot = Path.GetFullPath(args[i]);
            else if (option == "--skin")
                skin = args[i] is "dark" or "light" or "modern" or "futuristic" or "medieval" ? args[i] : throw new ArgumentException("Unknown skin ID.");
            else
                page = args[i] switch
                {
                    "controls" => 0,
                    "layout" => 1,
                    "advanced" => 2,
                    "curve" => 3,
                    "tools" => 4,
                    "bars" => 5,
                    "fonts" => 6,
                    "native" => 7,
                    "assets" => 8,
                    "layouts" => 9,
                    "inspector" => 10,
                    "styling" => 11,
                    "canvas" => 12,
                    "viewport" => 13,
                    _ => throw new ArgumentException("Unknown gallery page. Use --help.")
                };
        }

        return new ExampleOptions(ExampleFont.Resolve(font), snapshot, page, skin);
    }
}
