namespace PNC1050.Diagnostics;

public sealed class DiagnosticSnapshot
{
    public string PortName { get; init; } = "";
    public int BaudRate { get; init; }
    public int DataBits { get; init; }
    public string Parity { get; init; } = "";
    public string StopBits { get; init; } = "";
    public string FlowControl { get; init; } = "";
    public long BytesTransmitted { get; init; }
    public long BytesRemaining { get; init; }
    public double TransmissionRateBytesPerSec { get; init; }
    public string? CurrentCommand { get; init; }
    public string MachineStatus { get; init; } = "Idle";
    public string? LastError { get; init; }
    public IReadOnlyList<string> CommunicationLog { get; init; } = Array.Empty<string>();
}
