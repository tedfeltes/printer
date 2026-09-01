namespace PNC1050.Serial;

using System.Net.Sockets;
using System.Text;
using PNC1050.Core;
using PNC1050.Logging;

/// <summary>
/// Raw TCP client transport for serial device servers / <c>PNC1050.TcpSerialBridge</c>.
/// Sends paced ASCII CAMM-GL bytes with no Telnet or RFC2217 framing.
/// </summary>
public sealed class TcpSerialTransport : ISerialTransport
{
    private readonly PlotLogger _logger;
    private readonly ControlledTransmission _tx;
    private TcpClient? _client;
    private NetworkStream? _stream;

    public TcpSerialTransport(SerialSettings settings, PlotLogger? logger = null)
    {
        Settings = settings;
        _logger = logger ?? new PlotLogger();
        _tx = new ControlledTransmission(settings, _logger, settings.EndpointLabel, WriteSliceAsync);
    }

    public SerialSettings Settings { get; }
    public bool IsOpen => _client?.Connected == true && _stream is not null;
    public long BytesTransmitted => _tx.BytesTransmitted;
    public long BytesRemaining => _tx.BytesRemaining;
    public string? CurrentCommandPreview => _tx.CurrentCommandPreview;
    public bool IsPaused => _tx.IsPaused;

    public async Task OpenAsync(CancellationToken cancellationToken = default)
    {
        Settings.ValidateForOpen();
        try
        {
            _logger.Info($"Opening TCP {Settings.TcpEndpoint}");
            _logger.Info(Settings.Describe());
            _client = new TcpClient();
            using var reg = cancellationToken.Register(() =>
            {
                try { _client?.Close(); } catch { /* ignore */ }
            });
            await _client.ConnectAsync(Settings.TcpHost, Settings.TcpPort, cancellationToken)
                .ConfigureAwait(false);
            _stream = _client.GetStream();
            _stream.ReadTimeout = Settings.ReadTimeoutMs;
            _stream.WriteTimeout = Settings.WriteTimeoutMs;
            _logger.Info($"Opened {Settings.TcpEndpoint}");
        }
        catch (Exception)
        {
            await CloseAsync().ConfigureAwait(false);
            throw UserFacingErrors.CommunicationFailed(Settings.EndpointLabel);
        }
    }

    public Task CloseAsync()
    {
        try { _stream?.Dispose(); } catch { /* ignore */ }
        try { _client?.Dispose(); } catch { /* ignore */ }
        _stream = null;
        _client = null;
        _logger.Info("TCP endpoint closed");
        return Task.CompletedTask;
    }

    public Task WriteControlledAsync(string ascii, IProgress<TransmissionProgress>? progress = null,
        CancellationToken cancellationToken = default) =>
        WriteControlledAsync(Encoding.ASCII.GetBytes(ascii), progress, cancellationToken);

    public async Task WriteControlledAsync(byte[] data, IProgress<TransmissionProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (!IsOpen)
            throw UserFacingErrors.CommunicationFailed(Settings.EndpointLabel);
        await _tx.WriteAsync(data, progress, cancellationToken).ConfigureAwait(false);
    }

    public async Task<string> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        await OpenAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var init = Encoding.ASCII.GetBytes("IN;");
            await WriteSliceAsync(init, cancellationToken).ConfigureAwait(false);
            _logger.Info("PNC-1050 initialization sent over TCP");
            return $"PNC-1050 path OK via {Settings.TcpEndpoint} ({Settings.Describe()}).";
        }
        finally
        {
            await CloseAsync().ConfigureAwait(false);
        }
    }

    public void Pause() => _tx.Pause();
    public void Resume() => _tx.Resume();
    public void Cancel() => _tx.Cancel();

    private async Task WriteSliceAsync(byte[] slice, CancellationToken token)
    {
        if (_stream is null)
            throw new IOException("TCP stream not open.");
        await _stream.WriteAsync(slice, token).ConfigureAwait(false);
        await _stream.FlushAsync(token).ConfigureAwait(false);
    }

    public async ValueTask DisposeAsync()
    {
        await CloseAsync().ConfigureAwait(false);
        Dispose();
    }

    public void Dispose()
    {
        _tx.DisposeCts();
        _stream?.Dispose();
        _client?.Dispose();
    }
}
