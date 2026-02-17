using SyncWorker.Interfaces;

namespace SyncWorker;

public class Worker : BackgroundService
{
    private readonly ISyncJobService _syncJobService;

    public Worker(ISyncJobService syncJobService)
    {
        _syncJobService = syncJobService;
    }

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        await _syncJobService.RunJobs(cancellationToken);
    }
}