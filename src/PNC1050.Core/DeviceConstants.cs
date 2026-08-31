namespace PNC1050.Core;

/// <summary>
/// Authoritative PNC-1050 physical limits from Roland PNC-1050 User's Manual and
/// confirmed by official Roland RWD-029 (PNC1050.RPD / RDGCAMM1.INF).
/// Machine-specific calibration must NOT be hard-coded here.
/// </summary>
public static class DeviceConstants
{
    public const string ModelName = "ROLAND PNC-1050";
    public const string ProductDisplayName = "PNC-1050";

    /// <summary>Roland RWD-029 ModelType for this machine class.</summary>
    public const string ModelType = "CAMM1G";

    /// <summary>Maximum plotting width (Y axis / carriage travel) in mm.</summary>
    public const double MaxPlotWidthMm = 335.0;

    /// <summary>Maximum plotting length (X axis / feed) in mm.</summary>
    public const double MaxPlotLengthMm = 24998.0;

    /// <summary>
    /// Official Roland driver default page size (PNC1050.RPD *PageSize 335.0x1600.0).
    /// </summary>
    public const double OfficialDefaultPageWidthMm = 335.0;

    /// <summary>
    /// Official Roland driver default page length (PNC1050.RPD *PageSize 335.0x1600.0).
    /// </summary>
    public const double OfficialDefaultPageLengthMm = 1600.0;

    /// <summary>Software resolution mm/step (User's Manual; RPD *DefaultResolution 1016dpi).</summary>
    public const double SoftwareResolutionMm = 0.025;

    /// <summary>
    /// Equivalent device resolution in dpi from Roland RWD-029 PNC1050.RPD
    /// (*DefaultResolution: 1016dpi = 40 units/mm = 0.025 mm/step).
    /// </summary>
    public const int OfficialResolutionDpi = 1016;

    /// <summary>Hardware micro-step resolution mm/step.</summary>
    public const double HardwareResolutionMm = 0.003125;

    /// <summary>Maximum tool speed cm/sec.</summary>
    public const int MaxToolSpeedCmPerSec = 20;

    /// <summary>Supported pen numbers for plotting mode (Pen No. 1 to 8).</summary>
    public const int MinPenNumber = 1;
    public const int MaxPenNumber = 8;

    /// <summary>
    /// Factory / RWD-029 serial: 9600 8-N-1 Hardware (INF Port = ,9600,N,8,1,H).
    /// Xon/Xoff is not supported for serial CAMM-1 class devices (RWD-029 README).
    /// </summary>
    public const int DefaultBaudRate = 9600;
    public const int DefaultDataBits = 8;
    public const string DefaultParity = "None";
    public const int DefaultStopBits = 1;
    public const string DefaultFlowControl = "Hardware";

    /// <summary>
    /// Roland RWD-029 README: Xon/Xoff is not supported for RS-232C CAMM-1 connections;
    /// use Hardware (RTS/CTS) flow control only.
    /// </summary>
    public const bool XOnXOffSupported = false;

    /// <summary>Documented I/O buffer size returned by ESC.L (typically 1024 bytes).</summary>
    public const int TypicalIoBufferBytes = 1024;
}
