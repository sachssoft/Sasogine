using Sachssoft.Engine;
using Sachssoft.Engine.Diagnostics;
using System.Globalization;
using System.Text;

string root = Path.Combine(Path.GetTempPath(), "Sasogine.Diagnostics." + Guid.NewGuid().ToString("N"));
int assertions = 0;
try
{
    using var defaults = new GameConfiguration().Diagnostics;
    Check(ReferenceEquals(defaults.Logger, NullLogger.Instance), "Default logger is disabled.");
    Check(!defaults.IsEnabled(LogLevel.Critical), "Default logger rejects errors.");
    defaults.Log(LogLevel.Error, "Ignored.");

    string path = Path.Combine(root, "nested", "game.log");
    using (var logger = new FileLogger(path, LogLevel.Warning))
    {
        logger.Log(LogLevel.Info, "Ignored.");
        Check(!File.Exists(path), "Filtered messages do not create files.");
        Check(logger.IsEnabled(LogLevel.Warning), "Minimum severity is inclusive.");
        Check(!logger.IsEnabled((LogLevel)100), "Undefined severity is rejected.");
        logger.Log(LogLevel.Error, "Fehler – Grüße 世界", new InvalidOperationException("Asset failure."));
        logger.Log(LogLevel.Critical, "Critical failure.");
        logger.MinimumLevel = LogLevel.Debug;
        logger.Log(LogLevel.Debug, "Debug record.");
        Check(logger.LastError is null, "Successful writes report no file error.");
    }

    byte[] bytes = File.ReadAllBytes(path);
    string contents = new UTF8Encoding(false, true).GetString(bytes);
    Check(!contents.StartsWith('\uFEFF'), "Log uses UTF-8 without a BOM.");
    Check(contents.Contains("Fehler – Grüße 世界"), "Unicode content survives.");
    Check(contents.Contains("InvalidOperationException: Asset failure."), "Exception details are recorded.");
    Check(contents.Contains("[Critical] Critical failure."), "Critical records include severity.");
    Check(contents.Contains("[Debug] Debug record."), "Runtime filter updates take effect.");
    int timestampEnd = contents.IndexOf(']');
    Check(DateTimeOffset.TryParseExact(contents[1..timestampEnd], "O", CultureInfo.InvariantCulture,
        DateTimeStyles.None, out DateTimeOffset timestamp) && timestamp.Offset == TimeSpan.Zero, "UTC timestamp is parseable.");

    using (var append = new FileLogger(path))
        append.Log(LogLevel.Info, "Appended.");
    Check(File.ReadAllText(path).StartsWith(contents), "Append preserves prior content.");

    using (var reset = new FileLogger(path, LogLevel.Info, append: false))
    {
        reset.Log(LogLevel.Debug, "Ignored.");
        Check(File.ReadAllText(path).Contains("Appended."), "Filtered records do not clear the file.");
        reset.Log(LogLevel.Info, "First.");
        reset.Log(LogLevel.Info, "Second.");
        string[] lines = File.ReadAllLines(path);
        Check(lines.Length == 2 && lines[0].EndsWith("First.") && lines[1].EndsWith("Second."), "Clear occurs only on the first write.");
        reset.Dispose();
        reset.Log(LogLevel.Critical, "Ignored after disposal.");
        Check(!reset.IsEnabled(LogLevel.Critical) && File.ReadAllLines(path).Length == 2, "Disposed logger does not write.");
    }

    string concurrentPath = Path.Combine(root, "parallel.log");
    using (var parallel = new FileLogger(concurrentPath))
    {
        Parallel.For(0, 256, index => parallel.Log(LogLevel.Info, $"record-{index:D3}"));
        Check(parallel.LastError is null, "Parallel writes do not report errors.");
    }
    string[] parallelLines = File.ReadAllLines(concurrentPath);
    Check(parallelLines.Length == 256, "Every parallel record is present.");
    Check(parallelLines.Select(line => line[(line.LastIndexOf(' ') + 1)..]).Distinct().Count() == 256, "Parallel records remain distinct.");

    string blockedParent = Path.Combine(root, "blocked");
    File.WriteAllText(blockedParent, "Not a directory.");
    using (var retry = new FileLogger(Path.Combine(blockedParent, "game.log")))
    {
        retry.Log(LogLevel.Error, "Failed write.");
        Check(retry.LastError is not null, "I/O errors are contained.");
        File.Delete(blockedParent);
        retry.Log(LogLevel.Error, "Recovered write.");
        Check(retry.LastError is null && File.ReadAllText(retry.FilePath).Contains("Recovered write."), "Logger recovers after I/O failure.");
    }

    using var context = new DiagnosticsContext();
    var probe = new ProbeLogger();
    context.Logger = probe;
    context.Log(LogLevel.Info, "Custom destination.");
    Check(probe.Count == 1, "Custom logger receives messages.");
    context.Logger = probe;
    Check(probe.DisposalCount == 0, "Assigning the same logger does not dispose it.");
    probe.FailLogging = true;
    context.Log(LogLevel.Critical, "Original exception.", new Exception("Original."));
    Check(context.LastLoggingError is IOException, "Failed custom write does not propagate.");
    probe.FailFilter = true;
    Check(!context.IsEnabled(LogLevel.Error), "Failed custom filter does not propagate.");
    probe.FailDisposal = true;
    var replacement = new ProbeLogger();
    context.Logger = replacement;
    Check(probe.DisposalCount == 1 && context.LastLoggingError?.Message == "Disposal failed.", "Replacement disposes the prior logger and contains errors.");
    context.Log(LogLevel.Error, "Recovered custom destination.");
    Check(replacement.Count == 1, "Replacement remains usable.");
    context.Dispose();
    context.Dispose();
    Check(replacement.DisposalCount == 1, "Context disposes its logger exactly once.");
    context.Log(LogLevel.Error, "Ignored after disposal.");
    Check(replacement.Count == 1 && !context.IsEnabled(LogLevel.Error), "Disposed context rejects records.");
    Check(!defaults.IsEnabled(LogLevel.Error), "Independent contexts retain their own logger.");
    Console.WriteLine($"PASS: {assertions} diagnostics assertions. .NET {Environment.Version}");
}
finally
{
    if (Directory.Exists(root))
        Directory.Delete(root, true);
}

void Check(bool condition, string name)
{
    if (!condition)
        throw new InvalidOperationException(name);

    assertions++;
    Console.WriteLine($"PASS {name}");
}
