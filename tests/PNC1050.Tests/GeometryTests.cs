using PNC1050.Core;
using PNC1050.Geometry;

namespace PNC1050.Tests;

public class GeometryTests
{
    [Fact]
    public void Line_BoundingBox()
    {
        var doc = new VectorDocument();
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(100, 50)));
        var bb = doc.GetBoundingBox();
        Assert.Equal(100, bb.Width, 3);
        Assert.Equal(50, bb.Height, 3);
    }

    [Fact]
    public void Polyline_And_Rectangle()
    {
        var doc = new VectorDocument();
        doc.Add(new PolylineEntity(new[]
        {
            new Point2D(0, 0), new Point2D(10, 0), new Point2D(10, 20), new Point2D(0, 20), new Point2D(0, 0)
        }, true));
        Assert.Equal(4, doc.EstimateVectorCount());
        Assert.Equal(10, doc.GetBoundingBox().Width, 3);
        Assert.Equal(20, doc.GetBoundingBox().Height, 3);
    }

    [Fact]
    public void Circle_Approximation_Respects_Tolerance()
    {
        var approx = new CurveApproximator { CurveToleranceMm = 0.01 };
        var poly = approx.ApproximateCircle(new CircleEntity(new Point2D(0, 0), 50));
        Assert.True(poly.Vertices.Count > 8);
        Assert.True(poly.Closed);
        foreach (var v in poly.Vertices)
            Assert.InRange(v.DistanceTo(Point2D.Origin), 49.99, 50.01);
    }

    [Fact]
    public void Arc_Approximation()
    {
        var approx = new CurveApproximator { CurveToleranceMm = 0.05 };
        var poly = approx.ApproximateArc(new ArcEntity(new Point2D(0, 0), 10, 0, 90));
        Assert.True(poly.Vertices.Count >= 2);
        Assert.Equal(10, poly.Vertices[0].X, 2);
        Assert.Equal(0, poly.Vertices[0].Y, 2);
    }

    [Fact]
    public void Hatch_Density_Guard()
    {
        var gen = new HatchGenerator { MaxHatchLines = 100 };
        Assert.Throws<PlotException>(() =>
            gen.CreateRectangularHatch(new BoundingBox(0, 0, 1000, 1000), 0.1, 0));
    }
}
