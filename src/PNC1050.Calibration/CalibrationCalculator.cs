namespace PNC1050.Calibration;

/// <summary>
/// Computes X/Y calibration factors from a known nominal pattern vs measured physical plot.
/// </summary>
public static class CalibrationCalculator
{
    public static CalibrationData FromMeasured(
        double nominalXMm,
        double nominalYMm,
        double measuredXMm,
        double measuredYMm,
        CalibrationData? existing = null)
    {
        if (measuredXMm <= 0 || measuredYMm <= 0)
            throw new ArgumentException("Measured distances must be positive.");
        if (nominalXMm <= 0 || nominalYMm <= 0)
            throw new ArgumentException("Nominal distances must be positive.");

        var baseData = existing ?? CalibrationData.Identity;
        // If plot measures short, scale factor must increase for subsequent plots.
        var scaleX = baseData.ScaleX * (nominalXMm / measuredXMm);
        var scaleY = baseData.ScaleY * (nominalYMm / measuredYMm);

        return new CalibrationData
        {
            ScaleX = scaleX,
            ScaleY = scaleY,
            OffsetX = baseData.OffsetX,
            OffsetY = baseData.OffsetY,
            LastCalibratedUtc = DateTimeOffset.UtcNow,
            Notes = $"Nominal {nominalXMm:F3}x{nominalYMm:F3} mm; measured {measuredXMm:F3}x{measuredYMm:F3} mm"
        };
    }

    public static double DimensionalErrorPercent(double nominalMm, double measuredMm) =>
        nominalMm == 0 ? 0 : Math.Abs(measuredMm - nominalMm) / nominalMm * 100.0;
}
