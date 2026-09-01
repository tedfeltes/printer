namespace PNC1050.CammGl3;

using System.Text;

/// <summary>
/// ESC.<letter> device-control helpers from PNC-1050 User's Manual Ch. 4.2.
/// Used for buffer monitoring and handshake — not invented.
/// </summary>
public static class DeviceControlProtocol
{
    private const byte Esc = 0x1B;

    public static byte[] OutputRemainingBufferCapacity() => new[] { Esc, (byte)'.', (byte)'B' };
    public static byte[] OutputBufferPauseStatus() => new[] { Esc, (byte)'.', (byte)'O' };
    public static byte[] OutputRs232ErrorCode() => new[] { Esc, (byte)'.', (byte)'E' };
    public static byte[] OutputIoBufferSize() => new[] { Esc, (byte)'.', (byte)'L' };
    public static byte[] AbortCammGl3() => new[] { Esc, (byte)'.', (byte)'K' };
    public static byte[] AbortDeviceControl() => new[] { Esc, (byte)'.', (byte)'J' };
    public static byte[] InitializeDeviceControl() => new[] { Esc, (byte)'.', (byte)'R' };

    /// <summary>ESC.@ P1;P2: — odd P2 enables hardware handshake via DTR (Manual).</summary>
    public static byte[] EnableHardwareHandshake()
    {
        // ESC . @ 0 ; 1 :
        return Encoding.ASCII.GetBytes(".@0;1:");
    }
}
