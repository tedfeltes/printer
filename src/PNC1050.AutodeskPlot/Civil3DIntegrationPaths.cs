namespace PNC1050.AutodeskPlot;

/// <summary>
/// Resolves Autodesk Civil 3D / AutoCAD 2026 plot style and plotter configuration directories.
/// </summary>
public static class Civil3DIntegrationPaths
{
    public static IEnumerable<string> EnumeratePlotStyleFolders()
    {
        var candidates = new List<string>();
        var local = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var roamingCandidates = new[]
        {
            Path.Combine(local, "Autodesk", "C3D 2026", "enu", "Plotters", "Plot Styles"),
            Path.Combine(local, "Autodesk", "AutoCAD 2026", "R25.0", "enu", "Plotters", "Plot Styles"),
            Path.Combine(local, "Autodesk", "AutoCAD 2026", "enu", "Plotters", "Plot Styles"),
        };
        candidates.AddRange(roamingCandidates);

        var programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
        candidates.Add(Path.Combine(programData, "Autodesk", "C3D 2026", "enu", "Plotters", "Plot Styles"));

        return candidates.Distinct(StringComparer.OrdinalIgnoreCase);
    }

    public static IEnumerable<string> EnumeratePlotterFolders()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return new[]
        {
            Path.Combine(local, "Autodesk", "C3D 2026", "enu", "Plotters"),
            Path.Combine(local, "Autodesk", "AutoCAD 2026", "R25.0", "enu", "Plotters"),
            Path.Combine(local, "Autodesk", "AutoCAD 2026", "enu", "Plotters"),
        }.Distinct(StringComparer.OrdinalIgnoreCase);
    }

    public static string GetDriverSpoolFolder()
    {
        var path = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "PNC1050", "spool");
        Directory.CreateDirectory(path);
        return path;
    }
}
