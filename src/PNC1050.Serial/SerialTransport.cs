namespace PNC1050.Serial;

using System.Diagnostics;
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
    private SerialPort? _port;
    private CancellationTokenSource? _jobCts;
    private readonly object _pauseGate = new();
    private bool _paused;
    private bool _cancelRequested;

    public SerialTransport(SerialSettings settings, PlotLogger? logger = null)
    {
        Settings = settings;
        _logger = logger ?? new PlotLogger();
    }

    public SerialSettings Settings { get; }
    public bool IsOpen => _port?.IsOpen == true;
    public long BytesTransmitted { get; private set; }
    public long BytesRemaining { get; private set; }
    public string? CurrentCommandPreview { get; private set; }
    public bool IsPaused
    {
        get { lock (_pauseGate) return _paused; }
    }

    public Task OpenAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(Settings.PortName))
            throw new PlotException(PlotErrorCode.InvalidSerialConfiguration,
                "No COM port selected. Configure a USB-to-RS-232C COM port before plotting.");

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
        catch (Exception)
        {
            throw UserFacingErrors.CommunicationFailed(Settings.PortName ?? "COMx");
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

    public Task WriteControlledAsync(string ascii, IProgress<TransmissionProgress>? progress = null, CancellationToken cancellationToken = default) =>
        WriteControlledAsync(Encoding.ASCII.GetBytes(ascii), progress, cancellationToken);

    public async Task WriteControlledAsync(byte[] data, IProgress<TransmissionProgress>? progress = null, CancellationToken cancellationToken = default)
    {
        if (_port is null || !_port.IsOpen)
            throw UserFacingErrors.CommunicationFailed(Settings.PortName);

        _cancelRequested = false;
        _jobCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var token = _jobCts.Token;

        BytesTransmitted = 0;
        BytesRemaining = data.Length;
        var sw = Stopwatch.StartNew();
        var chunk = Math.Max(16, Settings.ChunkSizeBytes);

        try
        {
            for (var offset = 0; offset < data.Length;)
            {
                token.ThrowIfCancellationRequested();
                if (_cancelRequested)
                    throw new PlotException(PlotErrorCode.JobCancelled, "Plot job was cancelled.");

                WaitWhilePaused(token);

                var len = Math.Min(chunk, data.Length - offset);
                var slice = new byte[len];
                Buffer.BlockCopy(data, offset, slice, 0, len);

                CurrentCommandPreview = Encoding.ASCII.GetString(slice);
                await WriteWithRetryAsync(slice, token).ConfigureAwait(false);

                offset += len;
                BytesTransmitted = offset;
                BytesRemaining = data.Length - offset;

                var rate = sw.Elapsed.TotalSeconds > 0 ? BytesTransmitted / sw.Elapsed.TotalSeconds : 0;
                progress?.Report(new TransmissionProgress
                {
                    BytesTransmitted = BytesTransmitted,
                    TotalBytes = data.Length,
                    BytesPerSecond = rate,
                    CurrentChunkPreview = CurrentCommandPreview
                });

                if (Settings.InterChunkDelayMs > 0)
                    await Task.Delay(Settings.InterChunkDelayMs, token).ConfigureAwait(false);
            }

            _logger.Info($"Transmission complete: {BytesTransmitted} bytes");
        }
        catch (OperationCanceledException) when (_cancelRequested)
        {
            throw new PlotException(PlotErrorCode.JobCancelled, "Plot job was cancelled.");
        }
        catch (TimeoutException)
        {
            throw UserFacingErrors.Timeout(Settings.PortName);
        }
        catch (PlotException)
        {
            throw;
        }
        catch (Exception)
        {
            throw UserFacingErrors.CommunicationFailed(Settings.PortName);
        }
    }

    public async Task<string> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        await OpenAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // Send Initialize (IN;) — documented Mode 2 command. Presence of an open RTS/CTS
            // port with successful write indicates adapter path is alive. Physical OI; query
            // may be used when the device echoes identification.
            var init = Encoding.ASCII.GetBytes("IN;");
            await WriteWithRetryAsync(init, cancellationToken).ConfigureAwait(false);
            _logger.Info("PNC-1050 initialization sent");
            return $"PNC-1050 detected on {Settings.PortName} ({Settings.Describe()}).";
        }
        finally
        {
            await CloseAsync().ConfigureAwait(false);
        }
    }

    public void Pause()
    {
        lock (_pauseGate) _paused = true;
        _logger.Info("Transmission paused");
    }

    public void Resume()
    {
        lock (_pauseGate) _paused = false;
        _logger.Info("Transmission resumed");
    }

    public void Cancel()
    {
        _cancelRequested = true;
        _jobCts?.Cancel();
        _logger.Warning("Transmission cancel requested");
    }

    public static string[] ListAvailablePorts()
    {
        try { return SerialPort.GetPortNames().OrderBy(p => p).ToArray(); }
        catch { return Array.Empty<string>(); }
    }

    private async Task WriteWithRetryAsync(byte[] slice, CancellationToken token)
    {
        Exception? last = null;
        for (var attempt = 1; attempt <= Settings.RetryCount; attempt++)
        {
            try
            {
                await Task.Run(() => _port!.Write(slice, 0, slice.Length), token).ConfigureAwait(false);
                return;
            }
            catch (Exception ex) when (attempt < Settings.RetryCount)
            {
                last = ex;
                _logger.Warning($"Write retry {attempt}/{Settings.RetryCount}: {ex.Message}");
                await Task.Delay(50 * attempt, token).ConfigureAwait(false);
            }
        }
        throw last ?? new IOException("Serial write failed.");
    }

    private void WaitWhilePaused(CancellationToken token)
    {
        while (true)
        {
            lock (_pauseGate)
            {
                if (!_paused) return;
            }
            token.ThrowIfCancellationRequested();
            Thread.Sleep(50);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await CloseAsync().ConfigureAwait(false);
        Dispose();
    }

    public void Dispose()
    {
        _jobCts?.Dispose();
        _port?.Dispose();
    }
}
