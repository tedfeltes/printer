namespace PNC1050.Geometry;

using PNC1050.Core;

/// <summary>
/// Converts arcs/circles/ellipses into polylines using a configurable chordal tolerance in mm.
/// </summary>
public sealed class CurveApproximator
{
    public double CurveToleranceMm { get; set; } = 0.01;

    public PolylineEntity ApproximateArc(ArcEntity arc)
    {
        var sweep = NormalizeSweep(arc.StartAngleDeg, arc.EndAngleDeg, arc.CounterClockwise);
        var stepDeg = ChordToleranceToStepDegrees(arc.RadiusMm, CurveToleranceMm);
        var points = new List<Point2D>();
        var steps = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweep) / stepDeg));
        for (var i = 0; i <= steps; i++)
        {
            var t = (double)i / steps;
            var angle = arc.StartAngleDeg + sweep * t;
            var rad = angle * Math.PI / 180.0;
            points.Add(new Point2D(
                arc.Center.X + arc.RadiusMm * Math.Cos(rad),
                arc.Center.Y + arc.RadiusMm * Math.Sin(rad)));
        }
        return new PolylineEntity(points, Closed: false, arc.PenNumber);
    }

    public PolylineEntity ApproximateCircle(CircleEntity circle)
    {
        var poly = ApproximateArc(new ArcEntity(
            circle.Center, circle.RadiusMm, 0, 360, true, circle.PenNumber));
        return poly with { Closed = true };
    }

    public PolylineEntity ApproximateEllipse(EllipseEntity ellipse)
    {
        var stepDeg = ChordToleranceToStepDegrees(
            Math.Max(ellipse.RadiusXMm, ellipse.RadiusYMm), CurveToleranceMm);
        var steps = Math.Max(8, (int)Math.Ceiling(360.0 / stepDeg));
        var rot = ellipse.RotationDeg * Math.PI / 180.0;
        var cosR = Math.Cos(rot);
        var sinR = Math.Sin(rot);
        var points = new List<Point2D>(steps + 1);
        for (var i = 0; i <= steps; i++)
        {
            var a = 2 * Math.PI * i / steps;
            var lx = ellipse.RadiusXMm * Math.Cos(a);
            var ly = ellipse.RadiusYMm * Math.Sin(a);
            var x = ellipse.Center.X + lx * cosR - ly * sinR;
            var y = ellipse.Center.Y + lx * sinR + ly * cosR;
            points.Add(new Point2D(x, y));
        }
        return new PolylineEntity(points, Closed: true, ellipse.PenNumber);
    }

    public VectorDocument FlattenCurves(VectorDocument source)
    {
        var result = new VectorDocument
        {
            SourceFileName = source.SourceFileName,
            LayoutName = source.LayoutName
        };

        foreach (var entity in source.Entities)
        {
            switch (entity)
            {
                case ArcEntity arc:
                    result.Add(ApproximateArc(arc));
                    break;
                case CircleEntity circle:
                    result.Add(ApproximateCircle(circle));
                    break;
                case EllipseEntity ellipse:
                    result.Add(ApproximateEllipse(ellipse));
                    break;
                default:
                    result.Add(entity);
                    break;
            }
        }

        return result;
    }

    private static double ChordToleranceToStepDegrees(double radiusMm, double toleranceMm)
    {
        if (radiusMm <= 0 || toleranceMm <= 0)
            return 5.0;
        // chord length ≈ 2 r sin(θ/2) ≈ r θ (rad) for small θ; use chordal error ≈ r(1-cos(θ/2))
        var ratio = Math.Clamp(1.0 - toleranceMm / radiusMm, -1.0, 1.0);
        var halfAngle = Math.Acos(ratio);
        var stepRad = Math.Max(2 * halfAngle, 1e-4);
        return Math.Clamp(stepRad * 180.0 / Math.PI, 0.1, 30.0);
    }

    private static double NormalizeSweep(double start, double end, bool ccw)
    {
        var sweep = end - start;
        if (ccw)
        {
            while (sweep <= 0) sweep += 360;
            while (sweep > 360) sweep -= 360;
        }
        else
        {
            while (sweep >= 0) sweep -= 360;
            while (sweep < -360) sweep += 360;
        }
        return sweep;
    }
}
