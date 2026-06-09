using GameStop.Models;

namespace GameStop.Services;

public interface IProcessingRepository
{
    Task SaveProcessedAsync(ProcessingStatusRecord record, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ProcessingStatusRecord>> GetRecentAsync(int count = 50, CancellationToken cancellationToken = default);
}
