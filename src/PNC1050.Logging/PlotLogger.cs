namespace PNC1050.Logging;

using System.Text;
using PNC1050.Core;

public enum LogLevel
{
    Debug,
    Info,
    Warning,
    Error
}

public sealed class PlotLogger : IDisposable
{
    private readonly object _gate = new();
    private readonly List<string> _entries = new();
    private readonly StreamWriter? _writer;
    private bool _disposed;

    public string? LogFilePath { get; }
    public LogLevel MinimumLevel { get; set; } = LogLevel.Info;

    public PlotLogger(string? logDirectory = null)
    {
        if (!string.IsNullOrWhiteSpace(logDirectory))
        {
            Directory.CreateDirectory(logDirectory);
            LogFilePath = Path.Combine(logDirectory, $"pnc1050-{DateTime.Now:yyyyMMdd-HHmmss}.log");
            _writer = new StreamWriter(new FileStream(LogFilePath, FileMode.Create, FileAccess.Write, FileShare.Read))
            {
                AutoFlush = true
            };
            Info($"PNC-1050 Driver {VersionInfo.Version} log started");
        }
    }

    public void Info(string message) => Write(LogLevel.Info, message);
    public void Warning(string message) => Write(LogLevel.Warning, message);
    public void Error(string message) => Write(LogLevel.Error, message);
    public void Debug(string message) => Write(LogLevel.Debug, message);

    public void Write(LogLevel level, string message)
    {
        if (level < MinimumLevel) return;
        var line = $"[{DateTime.Now:HH:mm:ss}] [{level}] {message}";
        lock (_gate)
        {
            _entries.Add(line);
            _writer?.WriteLine(line);
        }
    }

    public IReadOnlyList<string> GetEntries()
    {
        lock (_gate) return _entries.ToList();
    }

    public string Export()
    {
        lock (_gate) return string.Join(Environment.NewLine, _entries);
    }

    public void ExportTo(string path)
    {
        File.WriteAllText(path, Export(), Encoding.UTF8);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _writer?.Dispose();
    }
}
