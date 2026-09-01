using PNC1050.Configuration;
using PNC1050.Core;
using PNC1050.Diagnostics;
using PNC1050.Logging;
using PNC1050.Paper;
using PNC1050.PlotQueue;
using PNC1050.Spooler;

Console.WriteLine($"{VersionInfo.ProductName} Spooler {VersionInfo.Version}");
Console.WriteLine("Vector companion spooler for Civil 3D 2026 / AutoCAD 2026 → PNC-1050");
Console.WriteLine();

var store = new ConfigurationStore();
var config = store.Load();
Directory.CreateDirectory(config.LogDirectory);
Directory.CreateDirectory(config.SpoolDirectory);
Directory.CreateDirectory(Path.Combine(config.SpoolDirectory, "PDF"));

using var logger = new PlotLogger(config.LogDirectory);
var queue = new PlotQueueService(logger);
var diagnostics = new DiagnosticsService(logger);
var pipeline = new PlotPipeline(logger, queue, diagnostics);

if (args.Length >= 1 && args[0] is "--plot" or "-p")
{
    if (args.Length < 2)
    {
        Console.Error.WriteLine("Usage: PNC1050.Spooler --plot <file.plt|file.pdf> [--paper 11x17] [--portrait] [--dry-run]");
        return 1;
    }

    var file = args[1];
    var paper = "11x17";
    var orientation = PaperOrientation.Landscape;
    var dryRun = args.Any(a => a is "--dry-run");
    for (var i = 2; i < args.Length; i++)
    {
        if (args[i] == "--paper" && i + 1 < args.Length) paper = args[++i];
        if (args[i] == "--portrait") orientation = PaperOrientation.Portrait;
    }

    var device = config.GetActiveDevice();
    if (device is null)
    {
        Console.Error.WriteLine("No device profile configured. Run PNC1050.ConfigUtility first.");
        return 2;
    }

    var result = await pipeline.ProcessAsync(device, file, paper, orientation, dryRun: dryRun);
    Console.WriteLine(result.Success
        ? $"Plot OK — job {result.Job.Id}, {result.Job.EstimatedPlotBytes} bytes"
          + (result.ArchivePdfPath is null ? "" : $", PDF {result.ArchivePdfPath}")
        : $"Plot FAILED — {result.Error}");
    return result.Success ? 0 : 3;
}

if (args.Length >= 1 && args[0] is "--watch" or "-w")
{
    using var watcher = new SpoolWatcher(config.SpoolDirectory, pipeline, store, logger);
    watcher.Start();
    Console.WriteLine($"Watching spool folder: {config.SpoolDirectory}");
    Console.WriteLine("  .plt from Civil 3D → plot + archive PDF under spool\\PDF\\");
    Console.WriteLine("  .pdf dropped in spool root → extract vectors and plot");
    Console.WriteLine("Press Ctrl+C to stop.");
    var exit = new TaskCompletionSource();
    Console.CancelKeyPress += (_, e) =>
    {
        e.Cancel = true;
        exit.TrySetResult();
    };
    await exit.Task;
    watcher.Stop();
    return 0;
}

Console.WriteLine("Commands:");
Console.WriteLine("  --watch                    Watch spool folder for Civil 3D plot jobs");
Console.WriteLine("  --plot <file.plt|file.pdf> Process HP-GL/PLT or vector PDF");
Console.WriteLine("    --paper 11x17            Paper size (Letter|Legal|11x17|335x1600)");
Console.WriteLine("    --portrait               Portrait orientation");
Console.WriteLine("    --dry-run                Convert without opening COM port");
return 0;
