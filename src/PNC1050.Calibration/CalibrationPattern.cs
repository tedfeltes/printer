namespace PNC1050.Calibration;

using PNC1050.Core;
using PNC1050.Geometry;

/// <summary>
/// Known calibration pattern: 100 mm H/V lines, 200 mm square, crosshair, origin marker.
/// </summary>
public static class CalibrationPattern
{
    public const double HorizontalLineMm = 100.0;
    public const double VerticalLineMm = 100.0;
    public const double SquareMm = 200.0;

    public static VectorDocument Create()
    {
        var doc = new VectorDocument { SourceFileName = "PNC1050_CALIBRATION" };

        // Origin marker (10 mm cross)
        doc.Add(new LineEntity(new Point2D(-5, 0), new Point2D(5, 0)));
        doc.Add(new LineEntity(new Point2D(0, -5), new Point2D(0, 5)));

        // 100 mm horizontal
        doc.Add(new LineEntity(new Point2D(0, 20), new Point2D(HorizontalLineMm, 20)));

        // 100 mm vertical
        doc.Add(new LineEntity(new Point2D(20, 0), new Point2D(20, VerticalLineMm)));

        // 200 mm square
        doc.Add(new PolylineEntity(new[]
        {
            new Point2D(0, 0),
            new Point2D(SquareMm, 0),
            new Point2D(SquareMm, SquareMm),
            new Point2D(0, SquareMm),
            new Point2D(0, 0)
        }, Closed: true));

        // Crosshair at square center
        var cx = SquareMm / 2;
        var cy = SquareMm / 2;
        doc.Add(new LineEntity(new Point2D(cx - 10, cy), new Point2D(cx + 10, cy)));
        doc.Add(new LineEntity(new Point2D(cx, cy - 10), new Point2D(cx, cy + 10)));

        return doc;
    }
}
