using PNC1050.AutodeskPlot;
using PNC1050.Configuration;
using PNC1050.Diagnostics;
using PNC1050.Logging;
using PNC1050.Paper;
using PNC1050.PlotQueue;
using PNC1050.Spooler;

namespace PNC1050.Tests;

public class HpglAndPipelineTests
{
    [Fact]
    public void HpglParser_Preserves_Vectors()
    {
        // 100 mm square at origin in machine units (40 units/mm)
        const string hpgl = "IN;SP1;PU0,0;PD4000,0;PD4000,4000;PD0,4000;PD0,0;PU;";
        var doc = new HpglParser().Parse(hpgl);
        Assert.True(doc.Entities.Count >= 4);
        var bb = doc.GetBoundingBox();
        Assert.Equal(100, bb.Width, 1);
        Assert.Equal(100, bb.Height, 1);
    }

    [Fact]
    public async Task Pipeline_DryRun_11x17()
    {
        var dir = Path.Combine(Path.GetTempPath(), "pnc1050-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var plt = Path.Combine(dir, "PNC_TEST_02.plt");
        // Small geometry well within 11x17
        await File.WriteAllTextAsync(plt, "IN;SP1;PU400,400;PD2000,400;PD2000,2000;PD400,2000;PD400,400;PU;");

        var configPath = Path.Combine(dir, "devices.json");
        var store = new ConfigurationStore(configPath);
        var config = ConfigurationStore.CreateDefault();
        config.SpoolDirectory = dir;
        config.LogDirectory = Path.Combine(dir, "logs");
        var device = config.Devices[0];
        device.Serial.PortName = "NULL";
        store.Save(config);

        using var logger = new PlotLogger(config.LogDirectory);
        var queue = new PlotQueueService(logger);
        var diagnostics = new DiagnosticsService(logger);
        var pipeline = new PlotPipeline(logger, queue, diagnostics);

        var result = await pipeline.ProcessAsync(
            device, plt, "11x17", PaperOrientation.Landscape,
            centerPlot: true, dryRun: true,
            outOfBoundsAction: Geometry.OutOfBoundsAction.ScaleToFit);

        Assert.True(result.Success, result.Error);
        Assert.False(string.IsNullOrEmpty(result.CammGl3));
        Assert.Contains("IN;", result.CammGl3);
        Assert.Contains("PD", result.CammGl3);
        Assert.True(File.Exists(result.PreviewSvgPath));
        Assert.False(string.IsNullOrEmpty(result.ArchivePdfPath));
        Assert.True(File.Exists(result.ArchivePdfPath));
        Assert.Equal(PlotJobStatus.Completed, result.Job.Status);
    }

    [Fact]
    public void Pdf_RoundTrip_Archive_Then_Parse()
    {
        var doc = new Geometry.VectorDocument();
        doc.Add(new Geometry.LineEntity(new Core.Point2D(10, 10), new Core.Point2D(100, 10), 1));
        doc.Add(new Geometry.LineEntity(new Core.Point2D(100, 10), new Core.Point2D(100, 80), 1));
        doc.Add(new Geometry.PolylineEntity(new[]
        {
            new Core.Point2D(10, 10), new Core.Point2D(10, 80), new Core.Point2D(100, 80)
        }, Closed: false, PenNumber: 2));

        var dir = Path.Combine(Path.GetTempPath(), "pnc1050-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var pdfPath = Path.Combine(dir, "roundtrip.pdf");
        PlotPdfWriter.Write(doc, PaperCatalog.Tabloid11x17, pdfPath);
        Assert.True(File.Exists(pdfPath));

        var parsed = new PdfVectorParser().ParseFile(pdfPath);
        Assert.True(parsed.Entities.Count >= 2);
        var bb = parsed.GetBoundingBox();
        Assert.True(bb.Width > 50);
        Assert.True(bb.Height > 40);
    }

    [Fact]
    public void Preview_Svg_Contains_Page()
    {
        var doc = new Geometry.VectorDocument();
        doc.Add(new Geometry.LineEntity(new Core.Point2D(10, 10), new Core.Point2D(50, 10)));
        var svg = PlotPreviewBuilder.BuildSvg(doc, PaperCatalog.Tabloid11x17);
        Assert.Contains("<svg", svg);
        Assert.Contains("<line", svg);
    }
}
