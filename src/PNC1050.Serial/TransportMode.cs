namespace PNC1050.Serial;

/// <summary>How plot data reaches the PNC-1050.</summary>
public enum TransportMode
{
    /// <summary>Direct local COM port (USB–RS-232).</summary>
    LocalSerial = 0,

    /// <summary>
    /// Raw TCP client to a serial device server or <c>PNC1050.TcpSerialBridge</c>
    /// (bytes in → RS-232 out; no Telnet/RFC2217 wrapping).
    /// </summary>
    TcpRaw = 1
}
