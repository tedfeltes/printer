namespace PNC1050.Calibration;

public sealed class CalibrationData
{
    public double ScaleX { get; set; } = 1.0;
    public double ScaleY { get; set; } = 1.0;
    public double OffsetX { get; set; }
    public double OffsetY { get; set; }
    public DateTimeOffset? LastCalibratedUtc { get; set; }
    public string? Notes { get; set; }

    public static CalibrationData Identity => new();
}
