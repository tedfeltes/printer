namespace PNC1050.Core;

/// <summary>
/// PNC-1050 software resolution is 0.025 mm/step (Roland PNC-1050 User's Manual).
/// </summary>
public static class Units
{
    /// <summary>Millimeters per machine coordinate unit (software resolution).</summary>
    public const double MmPerMachineUnit = 0.025;

    /// <summary>Machine units per millimeter.</summary>
    public const double MachineUnitsPerMm = 40.0;

    public static int MmToMachineUnits(double mm) =>
        (int)Math.Round(mm * MachineUnitsPerMm, MidpointRounding.AwayFromZero);

    public static double MachineUnitsToMm(int units) => units * MmPerMachineUnit;

    public static double InchesToMm(double inches) => inches * 25.4;

    public static double MmToInches(double mm) => mm / 25.4;
}
