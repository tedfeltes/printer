namespace PNC1050.Spooler;

using PNC1050.Configuration;
using PNC1050.Logging;
using PNC1050.Paper;

/// <summary>
/// Watches the Autodesk plot-to-file spool folder for .plt / .hpgl jobs and processes them.
/// This companion spooler preserves Civil 3D's normal Plot workflow while avoiding kernel drivers.
/// </summary>
public sealed class SpoolWatcher : IDisposable
{
    private readonly FileSystemWatcher _watcher;
    private readonly PlotPipeline _pipeline;
    private readonly ConfigurationStore _store;
    private readonly PlotLogger _logger;
    private readonly HashSet<string> _inFlight = new(StringComparer.OrdinalIgnoreCase);

    public SpoolWatcher(string spoolDirectory, PlotPipeline pipeline, ConfigurationStore store, PlotLogger logger)
    {
        Directory.CreateDirectory(spoolDirectory);
        _pipeline = pipeline;
        _store = store;
        _logger = logger;
        _watcher = new FileSystemWatcher(spoolDirectory)
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
            Filter = "*.*",
            EnableRaisingEvents = false
        };
        _watcher.Created += OnCreated;
        _watcher.Changed += OnCreated;
    }

    public void Start()
    {
        _watcher.EnableRaisingEvents = true;
        _logger.Info($"Spool watcher started: {_watcher.Path}");
    }

    public void Stop()
    {
        _watcher.EnableRaisingEvents = false;
        _logger.Info("Spool watcher stopped");
    }

    private async void OnCreated(object sender, FileSystemEventArgs e)
    {
        var ext = Path.GetExtension(e.FullPath).ToLowerInvariant();
        if (ext is not (".plt" or ".hpgl" or ".hgl" or ".pdf"))
            return;

        // Ignore our own PDF archives under spool/PDF/ — those are outputs from PLT jobs.
        // To plot a PDF, drop it in the spool root (same folder as .plt files).
        var parentName = Path.GetFileName(Path.GetDirectoryName(e.FullPath));
        if (ext == ".pdf" && string.Equals(parentName, "PDF", StringComparison.OrdinalIgnoreCase))
        {
            _logger.Info($"Skipping archive PDF (drop plottable PDFs in spool root): {e.Name}");
            return;
        }

        lock (_inFlight)
        {
            if (!_inFlight.Add(e.FullPath))
                return;
        }

        try
        {
            await WaitForFileReadyAsync(e.FullPath).ConfigureAwait(false);
            var config = _store.Load();
            var device = config.GetActiveDevice()
                         ?? throw new InvalidOperationException("No active PNC-1050 device configured.");

            // Default paper from job sidecar (.json) or 11x17
            var paper = "11x17";
            var orientation = PaperOrientation.Landscape;
            var sidecar = e.FullPath + ".job.json";
            if (File.Exists(sidecar))
            {
                var text = await File.ReadAllTextAsync(sidecar).ConfigureAwait(false);
                if (text.Contains("Letter", StringComparison.OrdinalIgnoreCase)) paper = "Letter";
                if (text.Contains("Legal", StringComparison.OrdinalIgnoreCase)) paper = "Legal";
                if (text.Contains("Portrait", StringComparison.OrdinalIgnoreCase))
                    orientation = PaperOrientation.Portrait;
            }

            _logger.Info($"Spool job detected: {e.Name}");
            var result = await _pipeline.ProcessAsync(
                device, e.FullPath, paper, orientation,
                centerPlot: true, dryRun: false).ConfigureAwait(false);

            if (!result.Success)
                _logger.Error(result.Error ?? "Plot failed");
        }
        catch (Exception ex)
        {
            _logger.Error($"Spool processing error: {ex.Message}");
        }
        finally
        {
            lock (_inFlight) _inFlight.Remove(e.FullPath);
        }
    }

    private static async Task WaitForFileReadyAsync(string path)
    {
        for (var i = 0; i < 50; i++)
        {
            try
            {
                using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None);
                if (stream.Length > 0) return;
            }
            catch (IOException)
            {
                await Task.Delay(100).ConfigureAwait(false);
            }
        }
    }

    public void Dispose() => _watcher.Dispose();
}
