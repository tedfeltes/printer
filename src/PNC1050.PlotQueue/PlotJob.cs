namespace PNC1050.PlotQueue;

public enum PlotJobStatus
{
    Queued,
    Preparing,
    Converting,
    Waiting,
    Transmitting,
    Paused,
    Completed,
    Cancelled,
    Error
}

public sealed class PlotJob
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string FileName { get; set; } = "";
    public string? LayoutName { get; set; }
    public string PaperSize { get; set; } = "";
    public string Scale { get; set; } = "1:1";
    public int VectorCount { get; set; }
    public long EstimatedPlotBytes { get; set; }
    public PlotJobStatus Status { get; set; } = PlotJobStatus.Queued;
    public string? ErrorMessage { get; set; }
    public string? DeviceProfileId { get; set; }
    public string? SourcePlotPath { get; set; }
    public DateTimeOffset CreatedUtc { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? CompletedUtc { get; set; }
}
