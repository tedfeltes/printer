namespace PNC1050.AutodeskPlot;

using PNC1050.Core;
using PNC1050.Geometry;
using PNC1050.Pens;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Graphics;
using UglyToad.PdfPig.Graphics.Colors;

/// <summary>
/// Extracts stroked (and filled-outline) vector paths from a PDF — including Civil 3D
/// plot-to-PDF output — into a <see cref="VectorDocument"/> for the PNC-1050 pipeline.
/// Raster-only PDFs yield an empty document / error.
/// </summary>
public sealed class PdfVectorParser
{
    private const double MmPerPt = 25.4 / 72.0;
    private readonly PenManager _pens;

    public PdfVectorParser(PenManager? pens = null) => _pens = pens ?? new PenManager();

    public VectorDocument ParseFile(string path)
    {
        if (!File.Exists(path))
            throw new PlotException(PlotErrorCode.ConfigurationError, $"PDF not found: {path}");

        using var pdf = PdfDocument.Open(path);
        var doc = new VectorDocument { SourceFileName = Path.GetFileName(path) };
        var pathCount = 0;

        foreach (var page in pdf.GetPages())
        {
            foreach (var pdfPath in page.Paths)
            {
                if (pdfPath.IsClipping)
                    continue;
                // Prefer stroked geometry; for fill-only, take the outline (Civil 3D often strokes).
                if (!pdfPath.IsStroked && !pdfPath.IsFilled)
                    continue;

                var pen = MapColorToPen(pdfPath.IsStroked ? pdfPath.StrokeColor : pdfPath.FillColor);
                foreach (var subpath in pdfPath)
                {
                    var poly = SubpathToPolyline(subpath, pen);
                    if (poly is null || poly.Vertices.Count < 2)
                        continue;
                    doc.Add(poly);
                    pathCount++;
                }
            }
        }

        if (pathCount == 0)
            throw new PlotException(PlotErrorCode.ConfigurationError,
                "No vector paths found in PDF. Raster-only PDFs cannot be plotted; " +
                "use a Civil 3D vector PDF or drop the original .plt into the spool folder.");

        return doc;
    }

    private static PolylineEntity? SubpathToPolyline(PdfSubpath subpath, int pen)
    {
        var pts = new List<Point2D>();
        var closed = false;

        foreach (var command in subpath.Commands)
        {
            switch (command)
            {
                case PdfSubpath.Move move:
                    pts.Add(ToMm(move.Location));
                    break;
                case PdfSubpath.Line line:
                    if (pts.Count == 0)
                        pts.Add(ToMm(line.From));
                    pts.Add(ToMm(line.To));
                    break;
                case PdfSubpath.CubicBezierCurve curve:
                    FlattenCubic(pts, curve);
                    break;
                case PdfSubpath.QuadraticBezierCurve quad:
                    FlattenQuadratic(pts, quad);
                    break;
                case PdfSubpath.Close:
                    closed = true;
                    break;
            }
        }

        if (pts.Count < 2)
            return null;

        // Collapse duplicate consecutive points
        var cleaned = new List<Point2D> { pts[0] };
        for (var i = 1; i < pts.Count; i++)
        {
            if (Math.Abs(pts[i].X - cleaned[^1].X) > 1e-6 || Math.Abs(pts[i].Y - cleaned[^1].Y) > 1e-6)
                cleaned.Add(pts[i]);
        }
        if (cleaned.Count < 2)
            return null;

        return new PolylineEntity(cleaned, closed, pen);
    }

    private static void FlattenCubic(List<Point2D> pts, PdfSubpath.CubicBezierCurve curve)
    {
        var p0 = pts.Count > 0 ? pts[^1] : ToMm(curve.StartPoint);
        if (pts.Count == 0)
            pts.Add(p0);
        var p1 = ToMm(curve.FirstControlPoint);
        var p2 = ToMm(curve.SecondControlPoint);
        var p3 = ToMm(curve.EndPoint);
        const int steps = 12;
        for (var i = 1; i <= steps; i++)
        {
            var t = i / (double)steps;
            pts.Add(CubicPoint(p0, p1, p2, p3, t));
        }
    }

    private static void FlattenQuadratic(List<Point2D> pts, PdfSubpath.QuadraticBezierCurve curve)
    {
        var p0 = pts.Count > 0 ? pts[^1] : ToMm(curve.StartPoint);
        if (pts.Count == 0)
            pts.Add(p0);
        var p1 = ToMm(curve.ControlPoint);
        var p2 = ToMm(curve.EndPoint);
        const int steps = 10;
        for (var i = 1; i <= steps; i++)
        {
            var t = i / (double)steps;
            var u = 1 - t;
            pts.Add(new Point2D(
                u * u * p0.X + 2 * u * t * p1.X + t * t * p2.X,
                u * u * p0.Y + 2 * u * t * p1.Y + t * t * p2.Y));
        }
    }

    private static Point2D CubicPoint(Point2D p0, Point2D p1, Point2D p2, Point2D p3, double t)
    {
        var u = 1 - t;
        var x = u * u * u * p0.X + 3 * u * u * t * p1.X + 3 * u * t * t * p2.X + t * t * t * p3.X;
        var y = u * u * u * p0.Y + 3 * u * u * t * p1.Y + 3 * u * t * t * p2.Y + t * t * t * p3.Y;
        return new Point2D(x, y);
    }

    private static Point2D ToMm(PdfPoint p) => new(p.X * MmPerPt, p.Y * MmPerPt);

    private int MapColorToPen(IColor? color)
    {
        if (color is null)
            return 1;

        try
        {
            var rgb = color.ToRGBValues();
            var r = (int)Math.Clamp(Math.Round(rgb.Item1 * 255), 0, 255);
            var g = (int)Math.Clamp(Math.Round(rgb.Item2 * 255), 0, 255);
            var b = (int)Math.Clamp(Math.Round(rgb.Item3 * 255), 0, 255);
            // Heuristic ACI-ish mapping for common Civil 3D / CTB colors
            if (r > 200 && g < 80 && b < 80) return Math.Min(7, _pens.Pens.Count >= 7 ? 7 : 1);
            if (r < 80 && g < 80 && b > 200) return Math.Min(8, _pens.Pens.Count >= 8 ? 8 : 1);
            if (r < 40 && g < 40 && b < 40) return 1;
            if (r < 90 && g < 90 && b < 90) return 2;
            return 1;
        }
        catch
        {
            return 1;
        }
    }
}
