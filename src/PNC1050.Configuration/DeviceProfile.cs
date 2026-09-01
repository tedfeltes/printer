namespace PNC1050.Configuration;

using PNC1050.Calibration;
using PNC1050.Core;
using PNC1050.Paper;
using PNC1050.Pens;
using PNC1050.Serial;

/// <summary>
/// Per-machine PNC-1050 configuration. Supports multiple physical machines
/// (e.g. "PNC-1050 - Office" on COM5, "PNC-1050 - Shop" on COM7).
/// </summary>
public sealed class DeviceProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string DisplayName { get; set; } = DeviceConstants.ProductDisplayName;
    public string Model { get; set; } = DeviceConstants.ModelName;

    public double MaxPlotWidthMm { get; set; } = DeviceConstants.MaxPlotWidthMm;
    public double MaxPlotLengthMm { get; set; } = DeviceConstants.MaxPlotLengthMm;

    public SerialSettings Serial { get; set; } = new();
    public CalibrationData Calibration { get; set; } = CalibrationData.Identity;
    public List<PenDefinition> Pens { get; set; } = PenManager.CreateDefaultPens();
    public List<PaperSizeDto> PaperSizes { get; set; } = PaperSizeDto.Defaults();

    public double CurveToleranceMm { get; set; } = 0.01;
    public double DefaultToolSpeedCmPerSec { get; set; } = 10;
    public string CammGlMode { get; set; } = "Mode2";
    public bool EnableLogging { get; set; } = true;
    public int TransmissionChunkBytes { get; set; } = 256;
    public int TransmissionTimeoutMs { get; set; } = 3000;

    /// <summary>
    /// Regroup geometry by pen before CAMM encoding (default: pens 1→8)
    /// so the operator changes pens once per pen instead of interleaved.
    /// </summary>
    public PenSortMode PenSortMode { get; set; } = PenSortMode.ByNumber;
}

public sealed class PaperSizeDto
{
    public string Name { get; set; } = "";
    public double WidthMm { get; set; }
    public double HeightMm { get; set; }
    public double MarginLeftMm { get; set; } = 5;
    public double MarginRightMm { get; set; } = 5;
    public double MarginTopMm { get; set; } = 5;
    public double MarginBottomMm { get; set; } = 5;
    public bool IsCustom { get; set; }

    public PaperSize ToPaperSize() => new()
    {
        Name = Name,
        WidthMm = WidthMm,
        HeightMm = HeightMm,
        MarginLeftMm = MarginLeftMm,
        MarginRightMm = MarginRightMm,
        MarginTopMm = MarginTopMm,
        MarginBottomMm = MarginBottomMm,
        IsCustom = IsCustom
    };

    public static List<PaperSizeDto> Defaults() =>
        PaperCatalog.StandardSizes.Select(From).ToList();

    public static PaperSizeDto From(PaperSize p) => new()
    {
        Name = p.Name,
        WidthMm = p.WidthMm,
        HeightMm = p.HeightMm,
        MarginLeftMm = p.MarginLeftMm,
        MarginRightMm = p.MarginRightMm,
        MarginTopMm = p.MarginTopMm,
        MarginBottomMm = p.MarginBottomMm,
        IsCustom = p.IsCustom
    };
}
