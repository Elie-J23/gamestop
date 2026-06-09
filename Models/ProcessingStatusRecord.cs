namespace GameStop.Models;

public class ProcessingStatusRecord
{
    public Guid EventId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? ResultMessage { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime ProcessedUtc { get; set; }
}
