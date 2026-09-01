namespace PNC1050.Serial;

using System.Diagnostics;
using System.Text;
using PNC1050.Core;
using PNC1050.Logging;

/// <summary>Shared paced write loop (chunk / pause / retry) for COM and TCP transports.</summary>
internal sealed class ControlledTransmission
{
    private readonly SerialSettings _settings;
    private readonly PlotLogger _logger;
    private readonly Func<byte[], CancellationToken, Task> _writeSlice;
    private readonly string _endpointLabel;
    private readonly object _pauseGate = new();
    private bool _paused;
    private bool _cancelRequested;
    private CancellationTokenSource? _jobCts;

    public ControlledTransmission(
        SerialSettings settings,
        PlotLogger logger,
        string endpointLabel,
        Func<byte[], CancellationToken, Task> writeSlice)
    {
        _settings = settings;
        _logger = logger;
        _endpointLabel = endpointLabel;
        _writeSlice = writeSlice;
    }

    public long BytesTransmitted { get; private set; }
    public long BytesRemaining { get; private set; }
    public string? CurrentCommandPreview { get; private set; }
    public bool IsPaused
    {
        get { lock (_pauseGate) return _paused; }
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

    public async Task WriteAsync(
        byte[] data,
        IProgress<TransmissionProgress>? progress,
        CancellationToken cancellationToken)
    {
        _cancelRequested = false;
        _jobCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var token = _jobCts.Token;

        BytesTransmitted = 0;
        BytesRemaining = data.Length;
        var sw = Stopwatch.StartNew();
        var chunk = Math.Max(16, _settings.ChunkSizeBytes);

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

                if (_settings.InterChunkDelayMs > 0)
                    await Task.Delay(_settings.InterChunkDelayMs, token).ConfigureAwait(false);
            }

            _logger.Info($"Transmission complete: {BytesTransmitted} bytes → {_endpointLabel}");
        }
        catch (OperationCanceledException) when (_cancelRequested)
        {
            throw new PlotException(PlotErrorCode.JobCancelled, "Plot job was cancelled.");
        }
        catch (TimeoutException)
        {
            throw UserFacingErrors.Timeout(_endpointLabel);
        }
        catch (PlotException)
        {
            throw;
        }
        catch (Exception)
        {
            throw UserFacingErrors.CommunicationFailed(_endpointLabel);
        }
    }

    private async Task WriteWithRetryAsync(byte[] slice, CancellationToken token)
    {
        Exception? last = null;
        for (var attempt = 1; attempt <= _settings.RetryCount; attempt++)
        {
            try
            {
                await _writeSlice(slice, token).ConfigureAwait(false);
                return;
            }
            catch (Exception ex) when (attempt < _settings.RetryCount && ex is not OperationCanceledException)
            {
                last = ex;
                _logger.Warning($"Write retry {attempt}/{_settings.RetryCount}: {ex.Message}");
                await Task.Delay(50 * attempt, token).ConfigureAwait(false);
            }
        }
        throw last ?? new IOException("Write failed.");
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

    public void DisposeCts() => _jobCts?.Dispose();
}
