using PNC1050.CammGl3;
using PNC1050.Core;
using PNC1050.Geometry;
using PNC1050.MachineAbstraction;

namespace PNC1050.Tests;

public class CammGl3Tests
{
    [Fact]
    public void Encoder_Emits_Documented_Commands()
    {
        var enc = new CammGl3Encoder();
        enc.Initialize();
        enc.SelectPen(1);
        enc.MoveTo(new Point2D(0, 0));
        enc.LineTo(new Point2D(100, 0)); // 100 mm → 4000 units
        enc.Terminate();
        var s = enc.GetEncodedStream();
        Assert.Contains("IN;", s);
        Assert.Contains("SP1;", s);
        Assert.Contains("PU0,0;", s);
        Assert.Contains("PD4000,0;", s);
        Assert.Contains("PU;", s);
    }

    [Fact]
    public void CommandReference_Documents_Source()
    {
        Assert.Contains("PNC-1050", CommandReference.SourceDocument);
        Assert.True(CommandReference.Mode2.ContainsKey("IN"));
        Assert.True(CommandReference.Mode2.ContainsKey("PU"));
        Assert.True(CommandReference.Mode2.ContainsKey("PD"));
        Assert.True(CommandReference.DeviceControl.ContainsKey("ESC.B"));
    }

    [Fact]
    public void GeometryToMachine_Polyline()
    {
        var doc = new VectorDocument();
        doc.Add(new LineEntity(new Point2D(0, 0), new Point2D(10, 10), 2));
        var cmds = new GeometryToMachine().Convert(doc);
        Assert.Contains(cmds, c => c is InitializeCommand);
        Assert.Contains(cmds, c => c is SelectPenCommand sp && sp.PenNumber == 2);
        Assert.Contains(cmds, c => c is MoveToCommand);
        Assert.Contains(cmds, c => c is LineToCommand);
        Assert.Contains(cmds, c => c is TerminateCommand);
    }

    [Fact]
    public void Invalid_Pen_Throws()
    {
        var enc = new CammGl3Encoder();
        Assert.Throws<PlotException>(() => enc.SelectPen(99));
    }

    [Fact]
    public void Units_RoundTrip()
    {
        Assert.Equal(40, Units.MmToMachineUnits(1));
        Assert.Equal(0.025, Units.MachineUnitsToMm(1), 6);
    }
}
