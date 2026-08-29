namespace PNC1050.PlotQueue;

using PNC1050.Logging;

public sealed class PlotQueueService
{
    private readonly List<PlotJob> _jobs = new();
    private readonly object _gate = new();
    private readonly PlotLogger _logger;

    public PlotQueueService(PlotLogger? logger = null)
    {
        _logger = logger ?? new PlotLogger();
    }

    public event Action<PlotJob>? JobChanged;

    public IReadOnlyList<PlotJob> GetJobs()
    {
        lock (_gate) return _jobs.ToList();
    }

    public PlotJob Enqueue(PlotJob job)
    {
        lock (_gate)
        {
            job.Status = PlotJobStatus.Queued;
            _jobs.Add(job);
        }
        _logger.Info($"Queued plot job {job.Id}: {job.FileName}");
        JobChanged?.Invoke(job);
        return job;
    }

    public void UpdateStatus(Guid id, PlotJobStatus status, string? error = null)
    {
        PlotJob? job;
        lock (_gate)
        {
            job = _jobs.FirstOrDefault(j => j.Id == id);
            if (job is null) return;
            job.Status = status;
            job.ErrorMessage = error;
            if (status is PlotJobStatus.Completed or PlotJobStatus.Cancelled or PlotJobStatus.Error)
                job.CompletedUtc = DateTimeOffset.UtcNow;
        }
        _logger.Info($"Job {id} → {status}" + (error is null ? "" : $": {error}"));
        if (job is not null) JobChanged?.Invoke(job);
    }

    public PlotJob? GetNextQueued()
    {
        lock (_gate)
            return _jobs.FirstOrDefault(j => j.Status == PlotJobStatus.Queued);
    }
}
