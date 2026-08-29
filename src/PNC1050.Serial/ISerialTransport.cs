namespace PNC1050.Serial;

public interface ISerialTransport : IAsyncDisposable, IDisposable
{
    bool IsOpen { get; }
    SerialSettings Settings { get; }
    long BytesTransmitted { get; }
    long BytesRemaining { get; }
    string? CurrentCommandPreview { get; }
    bool IsPaused { get; }

    Task OpenAsync(CancellationToken cancellationToken = default);
    Task CloseAsync();
    Task WriteControlledAsync(byte[] data, IProgress<TransmissionProgress>? progress = null, CancellationToken cancellationToken = default);
    Task WriteControlledAsync(string ascii, IProgress<TransmissionProgress>? progress = null, CancellationToken cancellationToken = default);
    Task<string> TestConnectionAsync(CancellationToken cancellationToken = default);
    void Pause();
    void Resume();
    void Cancel();
}

public sealed class TransmissionProgress
{
    public long BytesTransmitted { get; init; }
    public long TotalBytes { get; init; }
    public long BytesRemaining => TotalBytes - BytesTransmitted;
    public double BytesPerSecond { get; init; }
    public string? CurrentChunkPreview { get; init; }
}
