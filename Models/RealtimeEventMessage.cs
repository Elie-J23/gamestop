namespace GameStop.Models;

public class RealtimeEventMessage
{
    public Guid EventId { get; set; } = Guid.NewGuid();
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    // Azure Queue metadata (set only when dequeued)
    public string? QueueMessageId { get; set; }
    public string? QueuePopReceipt { get; set; }
}
