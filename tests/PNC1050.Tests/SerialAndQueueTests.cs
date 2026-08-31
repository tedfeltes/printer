using PNC1050.Logging;
using PNC1050.PlotQueue;
using PNC1050.Serial;

namespace PNC1050.Tests;

public class SerialAndQueueTests
{
    [Fact]
    public void FlowControl_Policy_Warns_On_XOnXOff()
    {
        var ok = new SerialSettings { FlowControl = FlowControlMode.Hardware };
        Assert.Null(ok.ValidateFlowControlPolicy());

        var bad = new SerialSettings { FlowControl = FlowControlMode.XOnXOff };
        Assert.Contains("not supported", bad.ValidateFlowControlPolicy());
    }

    [Fact]
    public void RolandPortString_Pnc1050_Default()
    {
        var p = RolandPortString.Parse(RolandPortString.Pnc1050Default);
        Assert.Equal("", p.PreferredPort);
        Assert.Equal(9600, p.BaudRate);
        Assert.Equal("None", p.ParityName);
        Assert.Equal(8, p.DataBits);
        Assert.Equal("One", p.StopBitsName);
        Assert.Equal(FlowControlMode.Hardware, p.FlowControl);

        var s = new SerialSettings();
        RolandPortString.ApplyTo(s, p);
        Assert.Equal(9600, s.BaudRate);
        Assert.Equal(FlowControlMode.Hardware, s.FlowControl);
        Assert.Equal(System.IO.Ports.Parity.None, s.Parity);
    }

    [Fact]
    public async Task NullTransport_Captures_Bytes()
    {
        using var t = new NullSerialTransport();
        await t.OpenAsync();
        await t.WriteControlledAsync("IN;PU0,0;PD100,0;PU;");
        Assert.Contains("IN;", t.CapturedText);
        Assert.True(t.BytesTransmitted > 0);
    }

    [Fact]
    public async Task TestConnection_DryRun()
    {
        using var t = new NullSerialTransport(new SerialSettings { PortName = "NULL" });
        var msg = await t.TestConnectionAsync();
        Assert.Contains("detected", msg);
    }

    [Fact]
    public void PlotQueue_Status_Transitions()
    {
        var q = new PlotQueueService(new PlotLogger());
        var job = q.Enqueue(new PlotJob { FileName = "test.plt", PaperSize = "11x17" });
        Assert.Equal(PlotJobStatus.Queued, job.Status);
        q.UpdateStatus(job.Id, PlotJobStatus.Converting);
        q.UpdateStatus(job.Id, PlotJobStatus.Transmitting);
        q.UpdateStatus(job.Id, PlotJobStatus.Completed);
        Assert.Equal(PlotJobStatus.Completed, q.GetJobs()[0].Status);
        Assert.NotNull(q.GetJobs()[0].CompletedUtc);
    }
}
