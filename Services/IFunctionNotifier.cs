using GameStop.Models;

namespace GameStop.Services;

public interface IFunctionNotifier
{
    Task NotifyProcessedAsync(ProcessingStatusRecord record, CancellationToken cancellationToken = default);
}
