namespace PNC1050.Diagnostics;

using System.Text;
using PNC1050.Logging;
using PNC1050.Serial;

public sealed class DiagnosticsService
{
    private readonly PlotLogger _logger;
    private double _lastRate;

    public DiagnosticsService(PlotLogger logger)
    {
        _logger = logger;
    }

    public DiagnosticSnapshot Capture(ISerialTransport transport, string machineStatus = "Idle", string? lastError = null)
    {
        var s = transport.Settings;
        return new DiagnosticSnapshot
        {
            PortName = s.PortName,
            BaudRate = s.BaudRate,
            DataBits = s.DataBits,
            Parity = s.Parity.ToString(),
            StopBits = s.StopBits.ToString(),
            FlowControl = s.FlowControl.ToString(),
            BytesTransmitted = transport.BytesTransmitted,
            BytesRemaining = transport.BytesRemaining,
            TransmissionRateBytesPerSec = _lastRate,
            CurrentCommand = transport.CurrentCommandPreview,
            MachineStatus = transport.IsPaused ? "Paused" : machineStatus,
            LastError = lastError,
            CommunicationLog = _logger.GetEntries()
        };
    }

    public void ObserveProgress(TransmissionProgress progress)
    {
        _lastRate = progress.BytesPerSecond;
    }

    public string FormatReport(DiagnosticSnapshot snap)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"COM port: {snap.PortName}");
        sb.AppendLine($"Baud: {snap.BaudRate}");
        sb.AppendLine($"Data bits: {snap.DataBits}");
        sb.AppendLine($"Parity: {snap.Parity}");
        sb.AppendLine($"Stop bits: {snap.StopBits}");
        sb.AppendLine($"Flow control: {snap.FlowControl}");
        sb.AppendLine($"Bytes transmitted: {snap.BytesTransmitted}");
        sb.AppendLine($"Bytes remaining: {snap.BytesRemaining}");
        sb.AppendLine($"Transmission rate: {snap.TransmissionRateBytesPerSec:F1} B/s");
        sb.AppendLine($"Current command: {snap.CurrentCommand}");
        sb.AppendLine($"Machine status: {snap.MachineStatus}");
        sb.AppendLine($"Errors: {snap.LastError ?? "(none)"}");
        return sb.ToString();
    }
}
