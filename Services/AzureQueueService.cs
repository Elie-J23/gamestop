using System.Text.Json;
using Azure.Storage.Queues;
using Azure.Storage.Queues.Models;
using GameStop.Models;

namespace GameStop.Services;

public class AzureQueueService : IQueueService
{
    private readonly QueueClient _queueClient;
    private readonly ILogger<AzureQueueService> _logger;

    public AzureQueueService(IConfiguration configuration, ILogger<AzureQueueService> logger)
    {
        _logger = logger;

        var connectionString = configuration["AzureStorage:ConnectionString"]
            ?? throw new InvalidOperationException("AzureStorage:ConnectionString is missing.");

        var queueName = configuration["AzureStorage:QueueName"] ?? "realtime-events";

        _queueClient = new QueueClient(connectionString, queueName);
        _queueClient.CreateIfNotExists();
    }

    public async Task EnqueueAsync(RealtimeEventMessage message, CancellationToken cancellationToken = default)
    {
        var json = JsonSerializer.Serialize(message);
        await _queueClient.SendMessageAsync(json, cancellationToken: cancellationToken);
    }

    public async Task<RealtimeEventMessage?> DequeueAsync(CancellationToken cancellationToken = default)
    {
        QueueMessage[] messages = await _queueClient.ReceiveMessagesAsync(
            maxMessages: 1,
            visibilityTimeout: TimeSpan.FromMinutes(1),
            cancellationToken: cancellationToken);

        var queueMessage = messages.FirstOrDefault();
        if (queueMessage is null)
        {
            return null;
        }

        var payload = JsonSerializer.Deserialize<RealtimeEventMessage>(queueMessage.MessageText);
        if (payload is null)
        {
            _logger.LogWarning("Unable to deserialize queue message with ID {MessageId}", queueMessage.MessageId);
            return null;
        }

        payload.QueueMessageId = queueMessage.MessageId;
        payload.QueuePopReceipt = queueMessage.PopReceipt;
        return payload;
    }

    public async Task DeleteMessageAsync(string messageId, string popReceipt, CancellationToken cancellationToken = default)
    {
        await _queueClient.DeleteMessageAsync(messageId, popReceipt, cancellationToken);
    }
}
