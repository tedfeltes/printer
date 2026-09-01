namespace PNC1050.Core;

/// <summary>
/// PNC-1050 software resolution is 0.025 mm/step (Roland PNC-1050 User's Manual;
/// Roland RWD-029 PNC1050.RPD *DefaultResolution: 1016dpi).
/// </summary>
public static class Units
{
    /// <summary>Millimeters per machine coordinate unit (software resolution).</summary>
    public const double MmPerMachineUnit = DeviceConstants.SoftwareResolutionMm;

    /// <summary>Machine units per millimeter (1016 dpi ⇒ 40 units/mm).</summary>
    public const double MachineUnitsPerMm = 1.0 / MmPerMachineUnit;

    public static int MmToMachineUnits(double mm) =>
        (int)Math.Round(mm * MachineUnitsPerMm, MidpointRounding.AwayFromZero);

    public static double MachineUnitsToMm(int units) => units * MmPerMachineUnit;

    public static double InchesToMm(double inches) => inches * 25.4;

    public static double MmToInches(double mm) => mm / 25.4;
}
