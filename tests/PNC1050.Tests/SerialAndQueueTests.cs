using PNC1050.Logging;
using PNC1050.PlotQueue;
using PNC1050.Serial;

namespace PNC1050.Tests;

public class SerialAndQueueTests
{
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
