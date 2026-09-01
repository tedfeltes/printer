namespace PNC1050.AutodeskPlot;

using System.Globalization;
using System.Text.RegularExpressions;
using PNC1050.Core;
using PNC1050.Geometry;
using PNC1050.Pens;

/// <summary>
/// Parses HP-GL / HP-GL/2 style vector streams emitted by Autodesk plotter configurations
/// into the internal vector geometry model (no rasterization).
/// Machine units in HP-GL are typically 0.025 mm — same as PNC-1050 software units.
/// </summary>
public sealed class HpglParser
{
    private static readonly Regex CommandRegex = new(
        @"([A-Za-z]{1,3})([^;]*);",
        RegexOptions.Compiled);

    private readonly PenManager _pens;

    public HpglParser(PenManager? pens = null)
    {
        _pens = pens ?? new PenManager();
    }

    public VectorDocument Parse(string hpgl)
    {
        var doc = new VectorDocument();
        var pen = 1;
        var absolute = true;
        var current = Point2D.Origin;
        var penDown = false;

        foreach (Match match in CommandRegex.Matches(hpgl))
        {
            var op = match.Groups[1].Value.ToUpperInvariant();
            var args = ParseArgs(match.Groups[2].Value);

            switch (op)
            {
                case "IN":
                case "DF":
                    absolute = true;
                    penDown = false;
                    break;
                case "PA":
                    absolute = true;
                    if (args.Count >= 2)
                        ProcessPoints(doc, ref current, ref penDown, absolute, pen, args, forceDown: penDown);
                    break;
                case "PR":
                    absolute = false;
                    if (args.Count >= 2)
                        ProcessPoints(doc, ref current, ref penDown, absolute, pen, args, forceDown: penDown);
                    break;
                case "PU":
                    penDown = false;
                    if (args.Count >= 2)
                        ProcessPoints(doc, ref current, ref penDown, absolute, pen, args, forceDown: false);
                    break;
                case "PD":
                    if (args.Count >= 2)
                        ProcessPoints(doc, ref current, ref penDown, absolute, pen, args, forceDown: true);
                    else
                        penDown = true;
                    break;
                case "SP":
                    if (args.Count >= 1)
                        pen = _pens.MapColorToPen((int)args[0]);
                    break;
                case "CI":
                    if (args.Count >= 1)
                    {
                        var radiusMm = Units.MachineUnitsToMm((int)Math.Round(args[0]));
                        doc.Add(new CircleEntity(current, radiusMm, pen));
                    }
                    break;
                case "AA":
                    if (args.Count >= 3)
                    {
                        var cx = Units.MachineUnitsToMm((int)Math.Round(args[0]));
                        var cy = Units.MachineUnitsToMm((int)Math.Round(args[1]));
                        var sweep = args[2];
                        var radius = current.DistanceTo(new Point2D(cx, cy));
                        var startAngle = Math.Atan2(current.Y - cy, current.X - cx) * 180.0 / Math.PI;
                        doc.Add(new ArcEntity(new Point2D(cx, cy), radius, startAngle, startAngle + sweep, sweep >= 0, pen));
                    }
                    break;
                // Other HP-GL commands intentionally ignored or deferred (LB text → vectorization upstream).
            }
        }

        return doc;
    }

    public VectorDocument ParseFile(string path)
    {
        var text = File.ReadAllText(path);
        var doc = Parse(text);
        doc.SourceFileName = Path.GetFileName(path);
        return doc;
    }

    private static void ProcessPoints(
        VectorDocument doc,
        ref Point2D current,
        ref bool penDown,
        bool absolute,
        int pen,
        List<double> args,
        bool forceDown)
    {
        for (var i = 0; i + 1 < args.Count; i += 2)
        {
            var x = Units.MachineUnitsToMm((int)Math.Round(args[i]));
            var y = Units.MachineUnitsToMm((int)Math.Round(args[i + 1]));
            Point2D next = absolute ? new Point2D(x, y) : current.Offset(x, y);

            if (forceDown || penDown)
                doc.Add(new LineEntity(current, next, pen));

            current = next;
            penDown = forceDown || penDown;
        }
    }

    private static List<double> ParseArgs(string raw)
    {
        var list = new List<double>();
        if (string.IsNullOrWhiteSpace(raw)) return list;
        foreach (var part in raw.Split(new[] { ',', ' ', '	' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (double.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
                list.Add(v);
        }
        return list;
    }
}
