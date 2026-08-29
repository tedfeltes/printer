namespace PNC1050.Core;

/// <summary>
/// Authoritative PNC-1050 physical limits from Roland PNC-1050 User's Manual (Appendix B / outline).
/// Machine-specific calibration must NOT be hard-coded here.
/// </summary>
public static class DeviceConstants
{
    public const string ModelName = "ROLAND PNC-1050";
    public const string ProductDisplayName = "PNC-1050";

    /// <summary>Maximum plotting width (Y axis / carriage travel) in mm.</summary>
    public const double MaxPlotWidthMm = 335.0;

    /// <summary>Maximum plotting length (X axis / feed) in mm.</summary>
    public const double MaxPlotLengthMm = 24998.0;

    /// <summary>Software resolution mm/step.</summary>
    public const double SoftwareResolutionMm = 0.025;

    /// <summary>Hardware micro-step resolution mm/step.</summary>
    public const double HardwareResolutionMm = 0.003125;

    /// <summary>Maximum tool speed cm/sec.</summary>
    public const int MaxToolSpeedCmPerSec = 20;

    /// <summary>Supported pen numbers for plotting mode (Pen No. 1 to 8).</summary>
    public const int MinPenNumber = 1;
    public const int MaxPenNumber = 8;

    /// <summary>Factory default serial: 9600 8-N-1 HARDWIRE (User's Manual defaults table).</summary>
    public const int DefaultBaudRate = 9600;
    public const int DefaultDataBits = 8;
    public const string DefaultParity = "None";
    public const int DefaultStopBits = 1;
    public const string DefaultFlowControl = "Hardware";

    /// <summary>Documented I/O buffer size returned by ESC.L (typically 1024 bytes).</summary>
    public const int TypicalIoBufferBytes = 1024;
}
