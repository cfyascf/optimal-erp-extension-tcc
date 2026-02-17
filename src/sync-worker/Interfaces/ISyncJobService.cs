using SyncWorker.Models;

namespace SyncWorker.Interfaces;

public interface ISyncJobService
{
    public Task RunJobs(CancellationToken cancellationToken);
}