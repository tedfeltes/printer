namespace PNC1050.Serial;

using System.IO.Ports;
using PNC1050.Core;

public enum FlowControlMode
{
    None,
    Hardware,
    XOnXOff
}

public sealed class SerialSettings
{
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

    public string Describe() =>
        $"{PortName} {BaudRate} {DataBits}-{Parity}-{StopBits} Flow={FlowControl}";
}
