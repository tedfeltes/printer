namespace PNC1050.Transform;

using PNC1050.Core;

/// <summary>
/// Dedicated coordinate transformation layer (kept separate from serial transport).
/// Applies: origin, scale, rotation, mirror, offset, then physical calibration.
/// </summary>
public sealed class CoordinateTransform
{
    public double OriginX { get; set; }
    public double OriginY { get; set; }
    public double ScaleX { get; set; } = 1.0;
    public double ScaleY { get; set; } = 1.0;
    public double RotationDegrees { get; set; }
    public bool MirrorX { get; set; }
    public bool MirrorY { get; set; }
    public double OffsetX { get; set; }
    public double OffsetY { get; set; }
    public double CalibrationScaleX { get; set; } = 1.0;
    public double CalibrationScaleY { get; set; } = 1.0;
    public double CalibrationOffsetX { get; set; }
    public double CalibrationOffsetY { get; set; }

    public Point2D Transform(Point2D cad)
    {
        // 1. Translate relative to origin
        var x = cad.X - OriginX;
        var y = cad.Y - OriginY;

        // 2. Mirror
        if (MirrorX) x = -x;
        if (MirrorY) y = -y;

        // 3. Scale
        x *= ScaleX;
        y *= ScaleY;

        // 4. Rotate about origin (degrees, CCW)
        if (Math.Abs(RotationDegrees) > 1e-12)
        {
            var rad = RotationDegrees * Math.PI / 180.0;
            var cos = Math.Cos(rad);
            var sin = Math.Sin(rad);
            var rx = x * cos - y * sin;
            var ry = x * sin + y * cos;
            x = rx;
            y = ry;
        }

        // 5. Plot offset
        x += OffsetX;
        y += OffsetY;

        // 6. Physical calibration
        x = x * CalibrationScaleX + CalibrationOffsetX;
        y = y * CalibrationScaleY + CalibrationOffsetY;

        return new Point2D(x, y);
    }

    public IEnumerable<Point2D> TransformAll(IEnumerable<Point2D> points) =>
        points.Select(Transform);
}
