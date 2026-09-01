namespace PNC1050.Pens;

using PNC1050.Core;
using PNC1050.Geometry;

/// <summary>
/// Estimates drawn path length (mm) for pen-group ordering.
/// </summary>
public static class EntityPathLength
{
    public static double EstimateMm(GeometryEntity entity) => entity switch
    {
        LineEntity line => line.Start.DistanceTo(line.End),
        PolylineEntity poly => PolylineLength(poly),
        ArcEntity arc => ArcLength(arc),
        CircleEntity circle => 2.0 * Math.PI * circle.RadiusMm,
        EllipseEntity ell => EllipsePerimeter(ell.RadiusXMm, ell.RadiusYMm),
        VectorTextEntity text => text.Strokes.Sum(PolylineLength),
        HatchEntity hatch => hatch.Lines.Sum(l => l.Start.DistanceTo(l.End)),
        _ => 0
    };

    private static double PolylineLength(PolylineEntity poly)
    {
        if (poly.Vertices.Count < 2) return 0;
        double sum = 0;
        for (var i = 1; i < poly.Vertices.Count; i++)
            sum += poly.Vertices[i - 1].DistanceTo(poly.Vertices[i]);
        if (poly.Closed && poly.Vertices.Count > 2)
            sum += poly.Vertices[^1].DistanceTo(poly.Vertices[0]);
        return sum;
    }

    private static double ArcLength(ArcEntity arc)
    {
        var sweep = arc.EndAngleDeg - arc.StartAngleDeg;
        if (arc.CounterClockwise)
        {
            while (sweep <= 0) sweep += 360;
            while (sweep > 360) sweep -= 360;
        }
        else
        {
            while (sweep >= 0) sweep -= 360;
            while (sweep < -360) sweep += 360;
        }
        return arc.RadiusMm * Math.Abs(sweep) * Math.PI / 180.0;
    }

    /// <summary>Ramanujan approximation for ellipse perimeter.</summary>
    private static double EllipsePerimeter(double a, double b)
    {
        if (a <= 0 || b <= 0) return 0;
        var h = Math.Pow(a - b, 2) / Math.Pow(a + b, 2);
        return Math.PI * (a + b) * (1 + 3 * h / (10 + Math.Sqrt(4 - 3 * h)));
    }
}
