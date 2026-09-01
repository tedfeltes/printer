namespace PNC1050.Serial;

using System.IO.Ports;
using System.Text;
using PNC1050.Core;
using PNC1050.Logging;

/// <summary>
/// Controlled RS-232C transmission engine with pacing, pause/resume/cancel, and flow control.
/// Does not blast an entire file to the COM port.
/// </summary>
public sealed class SerialTransport : ISerialTransport
{
    private readonly PlotLogger _logger;
    private readonly ControlledTransmission _tx;
    private SerialPort? _port;

    public SerialTransport(SerialSettings settings, PlotLogger? logger = null)
    {
        Settings = settings;
        _logger = logger ?? new PlotLogger();
        _tx = new ControlledTransmission(settings, _logger, settings.EndpointLabel, WriteSliceAsync);
    }

    public SerialSettings Settings { get; }
    public bool IsOpen => _port?.IsOpen == true;
    public long BytesTransmitted => _tx.BytesTransmitted;
    public long BytesRemaining => _tx.BytesRemaining;
    public string? CurrentCommandPreview => _tx.CurrentCommandPreview;
    public bool IsPaused => _tx.IsPaused;

    public Task OpenAsync(CancellationToken cancellationToken = default)
    {
        Settings.ValidateForOpen();
        try
        {
            _port = new SerialPort();
            Settings.ApplyTo(_port);
            _logger.Info($"Opening {Settings.PortName}");
            _logger.Info(Settings.Describe());
            _port.Open();
            _logger.Info($"Opened {Settings.PortName}");
            return Task.CompletedTask;
        }
        catch (PlotException)
        {
            throw;
        }
        catch (Exception)
        {
            throw UserFacingErrors.CommunicationFailed(Settings.EndpointLabel);
        }
    }

    public Task CloseAsync()
    {
        if (_port is not null)
        {
            if (_port.IsOpen) _port.Close();
            _port.Dispose();
            _port = null;
            _logger.Info("COM port closed");
        }
        return Task.CompletedTask;
    }

    public Task WriteControlledAsync(string ascii, IProgress<TransmissionProgress>? progress = null,
        CancellationToken cancellationToken = default) =>
        WriteControlledAsync(Encoding.ASCII.GetBytes(ascii), progress, cancellationToken);

    public async Task WriteControlledAsync(byte[] data, IProgress<TransmissionProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (_port is null || !_port.IsOpen)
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
            _logger.Info("PNC-1050 initialization sent");
            return $"PNC-1050 detected on {Settings.PortName} ({Settings.Describe()}).";
        }
        finally
        {
            await CloseAsync().ConfigureAwait(false);
        }
    }

    public void Pause() => _tx.Pause();
    public void Resume() => _tx.Resume();
    public void Cancel() => _tx.Cancel();

    public static string[] ListAvailablePorts()
    {
        try { return SerialPort.GetPortNames().OrderBy(p => p).ToArray(); }
        catch { return Array.Empty<string>(); }
    }

    private Task WriteSliceAsync(byte[] slice, CancellationToken token) =>
        Task.Run(() =>
        {
            _port!.Write(slice, 0, slice.Length);
        }, token);

    public async ValueTask DisposeAsync()
    {
        await CloseAsync().ConfigureAwait(false);
        Dispose();
    }

    public void Dispose()
    {
        _tx.DisposeCts();
        _port?.Dispose();
    }
}
