using PNC1050.Calibration;

namespace PNC1050.Tests;

public class CalibrationTests
{
    [Fact]
    public void Measured_Short_Increases_Scale()
    {
        var cal = CalibrationCalculator.FromMeasured(100, 100, 99.5, 100.2);
        Assert.True(cal.ScaleX > 1.0);
        Assert.True(cal.ScaleY < 1.0);
    }

    [Fact]
    public void Dimensional_Error()
    {
        var err = CalibrationCalculator.DimensionalErrorPercent(100, 99);
        Assert.Equal(1.0, err, 6);
    }

    [Fact]
    public void Pattern_Has_Expected_Extents()
    {
        var doc = CalibrationPattern.Create();
        var bb = doc.GetBoundingBox();
        Assert.True(bb.Width >= CalibrationPattern.SquareMm);
        Assert.True(bb.Height >= CalibrationPattern.SquareMm);
    }
}
