using PNC1050.Core;
using PNC1050.Paper;

namespace PNC1050.Tests;

public class PaperTests
{
    [Fact]
    public void Roland_Default_335x1600_From_RWD029()
    {
        var paper = PaperCatalog.RolandDefault;
        Assert.Equal("335x1600", paper.Name);
        Assert.Equal(DeviceConstants.OfficialDefaultPageWidthMm, paper.WidthMm, 3);
        Assert.Equal(DeviceConstants.OfficialDefaultPageLengthMm, paper.HeightMm, 3);
        Assert.Equal(0, paper.MarginLeftMm);
        Assert.Equal(0, paper.MarginRightMm);
        Assert.Equal(0, paper.MarginTopMm);
        Assert.Equal(0, paper.MarginBottomMm);
        paper.ValidateAgainstDevice();
        Assert.Same(PaperCatalog.RolandDefault, PaperCatalog.StandardSizes[0]);
    }

    [Fact]
    public void Letter_Legal_Custom()
    {
        Assert.Equal(Units.InchesToMm(8.5), PaperCatalog.Letter.WidthMm, 3);
        Assert.Equal(Units.InchesToMm(14), PaperCatalog.Legal.HeightMm, 3);
        var custom = PaperCatalog.CreateCustom("PNC-1050 CUSTOM", 335, 500);
        custom.ValidateAgainstDevice();
        Assert.True(custom.IsCustom);
    }

    [Fact]
    public void Tabloid_11x17_Portrait_And_Landscape()
    {
        var paper = PaperCatalog.Tabloid11x17;
        Assert.Equal(Units.InchesToMm(11), paper.WidthMm, 3);
        Assert.Equal(Units.InchesToMm(17), paper.HeightMm, 3);

        var landscape = paper.WithOrientation(PaperOrientation.Landscape);
        landscape.ValidateAgainstDevice();
        Assert.True(landscape.MachineWidthMm <= DeviceConstants.MaxPlotWidthMm);
        Assert.Equal(0, landscape.RequiredCadRotationDegrees);

        var portrait = paper.WithOrientation(PaperOrientation.Portrait);
        portrait.ValidateAgainstDevice();
        Assert.Equal(90, portrait.RequiredCadRotationDegrees);
        Assert.True(portrait.PrintableWidthMm > 0);
        Assert.True(portrait.PrintableHeightMm > 0);
    }

    [Fact]
    public void Oversized_Paper_Rejected()
    {
        var bad = PaperCatalog.CreateCustom("TooWide", 400, 400);
        Assert.Throws<PlotException>(() => bad.ValidateAgainstDevice());
    }

    [Fact]
    public void ScaleToFit_And_Center()
    {
        var calc = new PaperLayoutCalculator();
        var paper = PaperCatalog.Letter.WithOrientation(PaperOrientation.Portrait);
        var geom = new BoundingBox(0, 0, 500, 500);
        var scale = calc.ComputeUniformScaleToFit(geom, paper);
        Assert.True(scale < 1);
        var scaled = new BoundingBox(0, 0, 500 * scale, 500 * scale);
        var offset = calc.ComputeCenteringOffset(scaled, paper);
        Assert.True(offset.X >= 0);
        Assert.True(offset.Y >= 0);
    }
}
