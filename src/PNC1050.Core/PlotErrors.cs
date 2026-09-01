namespace PNC1050.Core;

public enum PlotErrorCode
{
    None = 0,
    ComPortUnavailable,
    UsbAdapterDisconnected,
    PlotterDisconnected,
    InvalidSerialConfiguration,
    CommunicationTimeout,
    BufferOverflow,
    UnsupportedGeometry,
    InvalidPageSize,
    InvalidPenSelection,
    OutOfBoundsGeometry,
    PlotterError,
    JobCancelled,
    ConfigurationError,
    FileNotFound
}

public sealed class PlotException : Exception
{
    public PlotErrorCode ErrorCode { get; }
    public IReadOnlyList<string> RemediationSteps { get; }

    public PlotException(PlotErrorCode code, string message, IEnumerable<string>? remediation = null, Exception? inner = null)
        : base(message, inner)
    {
        ErrorCode = code;
        RemediationSteps = remediation?.ToList() ?? new List<string>();
    }

    public string ToUserMessage()
    {
        if (RemediationSteps.Count == 0)
            return Message;

        var steps = string.Join(Environment.NewLine, RemediationSteps.Select((s, i) => $"{i + 1}. {s}"));
        return $"{Message}{Environment.NewLine}{Environment.NewLine}Check:{Environment.NewLine}{steps}";
    }
}

public static class UserFacingErrors
{
    public static PlotException CommunicationFailed(string port) =>
        new(PlotErrorCode.ComPortUnavailable,
            $"PNC-1050 communication failed.{Environment.NewLine}The USB-to-RS-232 adapter on {port} is not responding.",
            new[]
            {
                "USB connection",
                "Serial cable (must be true RS-232C, not TTL)",
                "PNC-1050 power",
                "COM port selection"
            });

    public static PlotException OutOfBounds(double drawingMm, double availableMm) =>
        new(PlotErrorCode.OutOfBoundsGeometry,
            $"PLOT EXTENT EXCEEDS PNC-1050 PRINTABLE AREA.{Environment.NewLine}Drawing: {drawingMm:F1} mm{Environment.NewLine}Available: {availableMm:F1} mm");

    public static PlotException Timeout(string port) =>
        new(PlotErrorCode.CommunicationTimeout,
            $"PNC-1050 communication timed out on {port}.",
            new[] { "Verify the plotter is powered on", "Confirm baud rate and flow control", "Retry the plot" });
}
