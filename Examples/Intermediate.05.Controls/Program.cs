namespace Sachssoft.Engine.Controls.Examples;

/// <summary>Entry point for the native Controls gallery.</summary>
internal static class Program
{
    /// <summary>Starts the example or displays its command-line help.</summary>
    /// <param name="args">The command-line arguments.</param>
    /// <returns>The process exit code.</returns>
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--help", StringComparer.Ordinal))
        {
            Console.WriteLine("Sasogine Controls example\n  --font <file.ttf>   Use your own font.\n  --snapshot <file.png>   Render one frame, save it, then exit.\n  --page controls|layout|advanced|curve|tools|bars|fonts|native|assets|layouts|inspector|styling|canvas|viewport   Select a gallery page.\n  --skin dark|light|modern|futuristic|medieval   Select a skin.");
            return 0;
        }

        try
        {
            using var application = new ControlsExampleApp(ExampleOptions.Parse(args));
            application.Run();
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }
}
