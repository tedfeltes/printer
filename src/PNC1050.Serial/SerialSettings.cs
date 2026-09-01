namespace PNC1050.Serial;

using System.IO.Ports;
using PNC1050.Core;

public enum FlowControlMode
{
    None,
    /// <summary>RTS/CTS + DTR (Roland RWD-029 / INF Port …,H). Required for PNC-1050.</summary>
    Hardware,
    /// <summary>
    /// Not supported for serial CAMM-1 class (Roland RWD-029 README). Kept for config
    /// migration only — prefer <see cref="Hardware"/>.
    /// </summary>
    XOnXOff
}

public sealed class SerialSettings
{
    /// <summary>Local COM or TCP client path.</summary>
    public TransportMode Transport { get; set; } = TransportMode.LocalSerial;

    public string PortName { get; set; } = "";
    public int BaudRate { get; set; } = DeviceConstants.DefaultBaudRate;
    public int DataBits { get; set; } = DeviceConstants.DefaultDataBits;
    public Parity Parity { get; set; } = Parity.None;
    public StopBits StopBits { get; set; } = StopBits.One;
    public FlowControlMode FlowControl { get; set; } = FlowControlMode.Hardware;
    public int ReadTimeoutMs { get; set; } = 3000;
    public int WriteTimeoutMs { get; set; } = 3000;
    public int RetryCount { get; set; } = 3;
    public int ChunkSizeBytes { get; set; } = 256;
    public int InterChunkDelayMs { get; set; } = 5;

    /// <summary>Hostname or IP of serial device server / TcpSerialBridge (TcpRaw mode).</summary>
    public string TcpHost { get; set; } = "127.0.0.1";

    /// <summary>Raw TCP port (common defaults: 9100, 4001, 23 — match your device server).</summary>
    public int TcpPort { get; set; } = 9100;

    public string TcpEndpoint => $"{TcpHost}:{TcpPort}";

    public string EndpointLabel => Transport == TransportMode.TcpRaw
        ? $"tcp://{TcpEndpoint}"
        : (string.IsNullOrWhiteSpace(PortName) ? "COMx" : PortName);

    /// <summary>
    /// Returns a warning when flow control is not the Roland-supported Hardware mode.
    /// </summary>
    public string? ValidateFlowControlPolicy()
    {
        if (Transport == TransportMode.TcpRaw)
        {
            // Host RTS/CTS is applied on the bridge / device-server side.
            return null;
        }

        if (FlowControl == FlowControlMode.XOnXOff && !DeviceConstants.XOnXOffSupported)
            return "Xon/Xoff is not supported for PNC-1050 RS-232C (Roland RWD-029). Use Hardware (RTS/CTS).";
        if (FlowControl == FlowControlMode.None)
            return "No flow control risks buffer overruns on the PNC-1050. Prefer Hardware (RTS/CTS).";
        return null;
    }

    public void ValidateForOpen()
    {
        if (Transport == TransportMode.TcpRaw)
        {
            if (string.IsNullOrWhiteSpace(TcpHost))
                throw new PlotException(PlotErrorCode.InvalidSerialConfiguration,
                    "TCP host is empty. Set the serial device server / bridge address.");
            if (TcpPort is < 1 or > 65535)
                throw new PlotException(PlotErrorCode.InvalidSerialConfiguration,
                    $"Invalid TCP port {TcpPort}.");
            return;
        }

        if (string.IsNullOrWhiteSpace(PortName))
            throw new PlotException(PlotErrorCode.InvalidSerialConfiguration,
                "No COM port selected. Configure a USB-to-RS-232C COM port before plotting.");
    }

    public void ApplyTo(SerialPort port)
    {
        port.PortName = PortName;
        port.BaudRate = BaudRate;
        port.DataBits = DataBits;
        port.Parity = Parity;
        port.StopBits = StopBits;
        port.ReadTimeout = ReadTimeoutMs;
        port.WriteTimeout = WriteTimeoutMs;
        port.Handshake = FlowControl switch
        {
            FlowControlMode.Hardware => Handshake.RequestToSend,
            FlowControlMode.XOnXOff => Handshake.XOnXOff,
            _ => Handshake.None
        };
        port.DtrEnable = FlowControl == FlowControlMode.Hardware;
        port.RtsEnable = FlowControl == FlowControlMode.Hardware;
    }

    public string Describe() => Transport == TransportMode.TcpRaw
        ? $"TCP {TcpEndpoint} (raw) local-serial-defaults {BaudRate} {DataBits}-{Parity}-{StopBits} Flow={FlowControl}"
        : $"{PortName} {BaudRate} {DataBits}-{Parity}-{StopBits} Flow={FlowControl}";
}
