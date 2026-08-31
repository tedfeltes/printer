namespace PNC1050.Paper;

using PNC1050.Core;

public static class PaperCatalog
{
    /// <summary>
    /// Official Roland RWD-029 default page (*PageSize 335.0x1600.0, *HWMargins 0 0 0 0).
    /// </summary>
    public static PaperSize RolandDefault { get; } = new()
    {
        Name = "335x1600",
        WidthMm = DeviceConstants.OfficialDefaultPageWidthMm,
        HeightMm = DeviceConstants.OfficialDefaultPageLengthMm,
        MarginLeftMm = 0,
        MarginRightMm = 0,
        MarginTopMm = 0,
        MarginBottomMm = 0
    };

    public static PaperSize Letter { get; } = new()
    {
        Name = "Letter",
        WidthMm = Units.InchesToMm(8.5),
        HeightMm = Units.InchesToMm(11)
    };

    public static PaperSize Legal { get; } = new()
    {
        Name = "Legal",
        WidthMm = Units.InchesToMm(8.5),
        HeightMm = Units.InchesToMm(14)
    };

    /// <summary>First-class 11×17 configuration (ANSI B / Tabloid).</summary>
    public static PaperSize Tabloid11x17 { get; } = new()
    {
        Name = "11x17",
        WidthMm = Units.InchesToMm(11),
        HeightMm = Units.InchesToMm(17)
    };

    public static PaperSize MaxWidthRoll { get; } = new()
    {
        Name = "PNC-1050 Max Width",
        WidthMm = DeviceConstants.MaxPlotWidthMm,
        HeightMm = 1000,
        IsCustom = true
    };

    public static IReadOnlyList<PaperSize> StandardSizes { get; } = new[]
    {
        RolandDefault, Letter, Legal, Tabloid11x17, MaxWidthRoll
    };

    public static PaperSize CreateCustom(string name, double widthMm, double lengthMm) => new()
    {
        Name = name,
        WidthMm = widthMm,
        HeightMm = lengthMm,
        IsCustom = true
    };

    public static PaperSize GetByName(string name) =>
        StandardSizes.FirstOrDefault(s =>
            string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase))
        ?? throw new PlotException(PlotErrorCode.InvalidPageSize, $"Unknown paper size '{name}'.");
}
