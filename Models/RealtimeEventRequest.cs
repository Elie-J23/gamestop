namespace GameStop.Models;

public class RealtimeEventRequest
{
    public string EventType { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public string Source { get; set; } = "GameStop.Web";
}
