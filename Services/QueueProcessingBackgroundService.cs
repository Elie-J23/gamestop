using GameStop.Hubs;
using GameStop.Models;
using Microsoft.AspNetCore.SignalR;

namespace GameStop.Services;

public class QueueProcessingBackgroundService : BackgroundService
{
    private readonly IQueueService _queueService;
    private readonly IProcessingRepository _repository;
    private readonly IFunctionNotifier _functionNotifier;
    private readonly IHubContext<ProcessingHub> _hubContext;
    private readonly ILogger<QueueProcessingBackgroundService> _logger;

    public QueueProcessingBackgroundService(
        IQueueService queueService,
        IProcessingRepository repository,
        IFunctionNotifier functionNotifier,
        IHubContext<ProcessingHub> hubContext,
        ILogger<QueueProcessingBackgroundService> logger)
    {
        _queueService = queueService;
        _repository = repository;
        _functionNotifier = functionNotifier;
        _hubContext = hubContext;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("QueueProcessingBackgroundService started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var message = await _queueService.DequeueAsync(stoppingToken);

                if (message is null)
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                    continue;
                }

                var statusRecord = new ProcessingStatusRecord
                {
                    EventId = message.EventId,
                    EventType = message.EventType,
                    Source = message.Source,
                    Status = "Processed",
                    ResultMessage = $"Processed payload length: {message.Payload.Length}",
                    CreatedUtc = message.CreatedUtc,
                    ProcessedUtc = DateTime.UtcNow
                };

                await _repository.SaveProcessedAsync(statusRecord, stoppingToken);
                await _functionNotifier.NotifyProcessedAsync(statusRecord, stoppingToken);

                var liveUpdate = new LiveStatusUpdate
                {
                    EventId = statusRecord.EventId,
                    EventType = statusRecord.EventType,
                    Status = statusRecord.Status,
                    Message = statusRecord.ResultMessage ?? "Processed",
                    TimestampUtc = statusRecord.ProcessedUtc
                };

                await _hubContext.Clients.All.SendAsync("statusUpdated", liveUpdate, stoppingToken);

                if (!string.IsNullOrWhiteSpace(message.QueueMessageId) &&
                    !string.IsNullOrWhiteSpace(message.QueuePopReceipt))
                {
                    await _queueService.DeleteMessageAsync(message.QueueMessageId, message.QueuePopReceipt, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // graceful shutdown
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while processing queue messages.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        _logger.LogInformation("QueueProcessingBackgroundService stopped.");
    }
}
