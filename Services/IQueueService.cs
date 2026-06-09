using GameStop.Models;

namespace GameStop.Services;

public interface IQueueService
{
    Task EnqueueAsync(RealtimeEventMessage message, CancellationToken cancellationToken = default);
    Task<RealtimeEventMessage?> DequeueAsync(CancellationToken cancellationToken = default);
    Task DeleteMessageAsync(string messageId, string popReceipt, CancellationToken cancellationToken = default);
}
