namespace PNC1050.Pens;

using PNC1050.Core;

/// <summary>
/// Maps Civil 3D/AutoCAD colors and lineweights to physical PNC-1050 pens (1–8).
/// </summary>
public sealed class PenManager
{
    private readonly List<PenDefinition> _pens;

    public PenManager(IEnumerable<PenDefinition>? pens = null)
    {
        _pens = pens?.ToList() ?? CreateDefaultPens();
    }

    public IReadOnlyList<PenDefinition> Pens => _pens;

    public static List<PenDefinition> CreateDefaultPens() => new()
    {
        new() { Number = 1, Description = "Fine", WidthMm = 0.18, Color = "Black", Enabled = true },
        new() { Number = 2, Description = "Thin", WidthMm = 0.25, Color = "Black", Enabled = true },
        new() { Number = 3, Description = "Medium", WidthMm = 0.35, Color = "Black", Enabled = true },
        new() { Number = 4, Description = "Thick", WidthMm = 0.50, Color = "Black", Enabled = true },
        new() { Number = 5, Description = "Heavy", WidthMm = 0.70, Color = "Black", Enabled = true },
        new() { Number = 6, Description = "Extra Fine", WidthMm = 0.13, Color = "Black", Enabled = true },
        new() { Number = 7, Description = "0.30 mm", WidthMm = 0.30, Color = "Red", Enabled = true },
        new() { Number = 8, Description = "0.35 mm color", WidthMm = 0.35, Color = "Blue", Enabled = true },
    };

    /// <summary>Default ACI color → pen mapping for engineering drawings.</summary>
    public int MapColorToPen(int aciColor)
    {
        // Colors 1–8 map directly; others cycle through enabled pens.
        var enabled = _pens.Where(p => p.Enabled).OrderBy(p => p.Number).ToList();
        if (enabled.Count == 0)
            throw new PlotException(PlotErrorCode.InvalidPenSelection, "No pens are enabled.");

        if (aciColor >= 1 && aciColor <= 8)
        {
            var direct = enabled.FirstOrDefault(p => p.Number == aciColor);
            if (direct is not null) return direct.Number;
        }

        var index = Math.Abs(aciColor) % enabled.Count;
        return enabled[index].Number;
    }

    /// <summary>
    /// Maps requested lineweight (mm) to the closest configured physical pen.
    /// Never silently discards lineweight information.
    /// </summary>
    public int MapLineweightToPen(double lineweightMm)
    {
        var enabled = _pens.Where(p => p.Enabled).ToList();
        if (enabled.Count == 0)
            throw new PlotException(PlotErrorCode.InvalidPenSelection, "No pens are enabled.");

        return enabled
            .OrderBy(p => Math.Abs(p.WidthMm - lineweightMm))
            .ThenBy(p => p.Number)
            .First()
            .Number;
    }

    public PenDefinition? GetPen(int number) =>
        _pens.FirstOrDefault(p => p.Number == number);
}
