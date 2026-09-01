namespace PNC1050.Serial;

using System.Text;
using PNC1050.Logging;

/// <summary>In-memory transport for tests and dry-run preview without hardware.</summary>
public sealed class NullSerialTransport : ISerialTransport
{
    private readonly PlotLogger _logger;
    private readonly MemoryStream _stream = new();

    public NullSerialTransport(SerialSettings? settings = null, PlotLogger? logger = null)
    {
        Settings = settings ?? new SerialSettings { PortName = "NULL" };
        _logger = logger ?? new PlotLogger();
    }

    public bool IsOpen { get; private set; }
    public SerialSettings Settings { get; }
    public long BytesTransmitted { get; private set; }
    public long BytesRemaining { get; private set; }
    public string? CurrentCommandPreview { get; private set; }
    public bool IsPaused { get; private set; }
    public byte[] CapturedBytes => _stream.ToArray();
    public string CapturedText => Encoding.ASCII.GetString(CapturedBytes);

    public Task OpenAsync(CancellationToken cancellationToken = default)
    {
        IsOpen = true;
        _logger.Info("NULL serial opened (dry-run)");
        return Task.CompletedTask;
    }

    public Task CloseAsync()
    {
        IsOpen = false;
        return Task.CompletedTask;
    }

    public Task WriteControlledAsync(string ascii, IProgress<TransmissionProgress>? progress = null, CancellationToken cancellationToken = default) =>
        WriteControlledAsync(Encoding.ASCII.GetBytes(ascii), progress, cancellationToken);

    public Task WriteControlledAsync(byte[] data, IProgress<TransmissionProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        _stream.Write(data, 0, data.Length);
        BytesTransmitted = data.Length;
        BytesRemaining = 0;
        CurrentCommandPreview = Encoding.ASCII.GetString(data, 0, Math.Min(64, data.Length));
        progress?.Report(new TransmissionProgress
        {
            BytesTransmitted = BytesTransmitted,
            TotalBytes = data.Length,
            BytesPerSecond = data.Length,
            CurrentChunkPreview = CurrentCommandPreview
        });
        return Task.CompletedTask;
    }

    public Task<string> TestConnectionAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult("PNC-1050 detected (NULL dry-run transport).");

    public void Pause() => IsPaused = true;
    public void Resume() => IsPaused = false;
    public void Cancel() { }

    public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
    public void Dispose() => _stream.Dispose();
}
