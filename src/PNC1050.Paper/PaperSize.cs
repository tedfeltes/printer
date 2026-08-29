namespace PNC1050.Paper;

using PNC1050.Core;

public enum PaperOrientation
{
    Portrait,
    Landscape
}

public sealed class PaperSize
{
    public string Name { get; set; } = "";

    /// <summary>Sheet dimension A in mm (as named by the user, e.g. 11" for 11x17).</summary>
    public double WidthMm { get; set; }

    /// <summary>Sheet dimension B in mm (as named by the user, e.g. 17" for 11x17).</summary>
    public double HeightMm { get; set; }

    public double MarginLeftMm { get; set; } = 5.0;
    public double MarginRightMm { get; set; } = 5.0;
    public double MarginTopMm { get; set; } = 5.0;
    public double MarginBottomMm { get; set; } = 5.0;
    public bool IsCustom { get; set; }

    /// <summary>
    /// Machine carriage axis span (must be ≤ 335 mm). Always the shorter sheet side
    /// unless both sides fit and orientation selects otherwise via rotation.
    /// </summary>
    public double MachineWidthMm => Math.Min(WidthMm, HeightMm);

    /// <summary>Machine feed axis span.</summary>
    public double MachineLengthMm => Math.Max(WidthMm, HeightMm);

    public double PrintableWidthMm => Math.Max(0, MachineWidthMm - MarginLeftMm - MarginRightMm);
    public double PrintableHeightMm => Math.Max(0, MachineLengthMm - MarginTopMm - MarginBottomMm);

    /// <summary>
    /// Printable area in machine coordinates: X = feed (length), Y = carriage (width),
    /// origin at lower-left of printable region.
    /// </summary>
    public BoundingBox PrintableArea => new(
        MarginLeftMm,
        MarginBottomMm,
        MarginLeftMm + PrintableHeightMm,
        MarginBottomMm + PrintableWidthMm);

    /// <summary>
    /// CAD orientation is recorded for layout/rotation. Physical machine axes always
    /// place the ≤335 mm side on the carriage.
    /// </summary>
    public PaperOrientation Orientation { get; set; } = PaperOrientation.Landscape;

    /// <summary>Degrees to rotate CAD geometry so it matches the selected orientation on-machine.</summary>
    public double RequiredCadRotationDegrees =>
        Orientation == PaperOrientation.Portrait ? 90.0 : 0.0;

    public PaperSize WithOrientation(PaperOrientation orientation)
    {
        return new PaperSize
        {
            Name = Name,
            WidthMm = WidthMm,
            HeightMm = HeightMm,
            MarginLeftMm = MarginLeftMm,
            MarginRightMm = MarginRightMm,
            MarginTopMm = MarginTopMm,
            MarginBottomMm = MarginBottomMm,
            IsCustom = IsCustom,
            Orientation = orientation
        };
    }

    public void ValidateAgainstDevice()
    {
        if (MachineWidthMm > DeviceConstants.MaxPlotWidthMm + 0.01)
            throw new PlotException(PlotErrorCode.InvalidPageSize,
                $"Paper carriage span {MachineWidthMm:F1} mm exceeds PNC-1050 max plotting width {DeviceConstants.MaxPlotWidthMm:F1} mm.");
        if (MachineLengthMm > DeviceConstants.MaxPlotLengthMm + 0.01)
            throw new PlotException(PlotErrorCode.InvalidPageSize,
                $"Paper feed span {MachineLengthMm:F1} mm exceeds PNC-1050 max plotting length {DeviceConstants.MaxPlotLengthMm:F1} mm.");
    }
}
