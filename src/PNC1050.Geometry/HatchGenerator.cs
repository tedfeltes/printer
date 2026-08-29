namespace PNC1050.Geometry;

using PNC1050.Core;

/// <summary>
/// Generates controlled hatch line geometry with density safeguards.
/// </summary>
public sealed class HatchGenerator
{
    public double DefaultSpacingMm { get; set; } = 2.0;
    public int MaxHatchLines { get; set; } = 50_000;

    public HatchEntity CreateRectangularHatch(
        BoundingBox area,
        double spacingMm,
        double angleDeg,
        int penNumber = 1)
    {
        spacingMm = Math.Max(spacingMm, 0.1);
        var lines = new List<LineEntity>();
        var rad = angleDeg * Math.PI / 180.0;
        var dx = Math.Cos(rad);
        var dy = Math.Sin(rad);
        var nx = -dy;
        var ny = dx;

        var cx = (area.MinX + area.MaxX) / 2;
        var cy = (area.MinY + area.MaxY) / 2;
        var diag = Math.Sqrt(area.Width * area.Width + area.Height * area.Height);
        var count = (int)Math.Ceiling(diag / spacingMm);
        if (count * 2 > MaxHatchLines)
            throw new PlotException(
                PlotErrorCode.UnsupportedGeometry,
                $"Hatch pattern too dense ({count * 2} lines). Increase hatch spacing or reduce area.");

        for (var i = -count; i <= count; i++)
        {
            var ox = cx + nx * i * spacingMm;
            var oy = cy + ny * i * spacingMm;
            var start = new Point2D(ox - dx * diag, oy - dy * diag);
            var end = new Point2D(ox + dx * diag, oy + dy * diag);
            var clipped = ClipLineToBox(start, end, area);
            if (clipped is not null)
                lines.Add(new LineEntity(clipped.Value.a, clipped.Value.b, penNumber));
        }

        return new HatchEntity(lines, spacingMm, penNumber);
    }

    private static (Point2D a, Point2D b)? ClipLineToBox(Point2D a, Point2D b, BoundingBox box)
    {
        // Liang-Barsky
        var dx = b.X - a.X;
        var dy = b.Y - a.Y;
        var u1 = 0.0;
        var u2 = 1.0;

        bool Clip(double p, double q)
        {
            if (Math.Abs(p) < 1e-12)
                return q >= 0;
            var r = q / p;
            if (p < 0)
            {
                if (r > u2) return false;
                if (r > u1) u1 = r;
            }
            else
            {
                if (r < u1) return false;
                if (r < u2) u2 = r;
            }
            return true;
        }

        if (!Clip(-dx, a.X - box.MinX)) return null;
        if (!Clip(dx, box.MaxX - a.X)) return null;
        if (!Clip(-dy, a.Y - box.MinY)) return null;
        if (!Clip(dy, box.MaxY - a.Y)) return null;
        if (u2 < u1) return null;

        return (
            new Point2D(a.X + u1 * dx, a.Y + u1 * dy),
            new Point2D(a.X + u2 * dx, a.Y + u2 * dy));
    }
}
