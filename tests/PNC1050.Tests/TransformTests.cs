using PNC1050.Core;
using PNC1050.Geometry;
using PNC1050.Transform;

namespace PNC1050.Tests;

public class TransformTests
{
    [Fact]
    public void Scale_Translation_Offset()
    {
        var t = new CoordinateTransform
        {
            OriginX = 10,
            OriginY = 10,
            ScaleX = 2,
            ScaleY = 3,
            OffsetX = 5,
            OffsetY = 7
        };
        var p = t.Transform(new Point2D(20, 30));
        // (20-10)*2+5 = 25; (30-10)*3+7 = 67
        Assert.Equal(25, p.X, 6);
        Assert.Equal(67, p.Y, 6);
    }

    [Fact]
    public void Rotation_90_CCW()
    {
        var t = new CoordinateTransform { RotationDegrees = 90 };
        var p = t.Transform(new Point2D(10, 0));
        Assert.Equal(0, p.X, 6);
        Assert.Equal(10, p.Y, 6);
    }

    [Fact]
    public void Mirroring()
    {
        var t = new CoordinateTransform { MirrorX = true };
        var p = t.Transform(new Point2D(5, 3));
        Assert.Equal(-5, p.X, 6);
        Assert.Equal(3, p.Y, 6);
    }

    [Fact]
    public void Calibration_Applied_Last()
    {
        var t = new CoordinateTransform
        {
            ScaleX = 1,
            CalibrationScaleX = 1.1,
            CalibrationOffsetX = 2
        };
        var p = t.Transform(new Point2D(10, 0));
        Assert.Equal(13, p.X, 6); // 10*1.1+2
    }

    [Fact]
    public void DocumentTransformer_Line()
    {
        var doc = new VectorDocument();
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(10, 0)));
        var t = new CoordinateTransform { ScaleX = 2, ScaleY = 2 };
        var outDoc = DocumentTransformer.Transform(doc, t);
        var line = Assert.IsType<LineEntity>(outDoc.Entities[0]);
        Assert.Equal(20, line.End.X, 6);
    }
}
