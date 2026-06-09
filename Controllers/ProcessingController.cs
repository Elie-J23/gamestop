using GameStop.Models;
using GameStop.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameStop.Controllers;

public class ProcessingController : Controller
{
    private readonly IQueueService _queueService;
    private readonly IProcessingRepository _repository;
    private readonly ILogger<ProcessingController> _logger;

    public ProcessingController(
        IQueueService queueService,
        IProcessingRepository repository,
        ILogger<ProcessingController> logger)
    {
        _queueService = queueService;
        _repository = repository;
        _logger = logger;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> SubmitEvent([FromBody] RealtimeEventRequest request, CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.EventType))
        {
            return BadRequest(new { error = "EventType is required." });
        }

        var message = new RealtimeEventMessage
        {
            EventId = Guid.NewGuid(),
            EventType = request.EventType,
            Payload = request.Payload ?? string.Empty,
            Source = string.IsNullOrWhiteSpace(request.Source) ? "GameStop.Web" : request.Source,
            CreatedUtc = DateTime.UtcNow
        };

        await _queueService.EnqueueAsync(message, cancellationToken);

        _logger.LogInformation("Enqueued event {EventId} of type {EventType}", message.EventId, message.EventType);

        return Ok(new
        {
            message = "Event submitted for processing.",
            eventId = message.EventId
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetRecentEvents(CancellationToken cancellationToken)
    {
        var records = await _repository.GetRecentAsync(50, cancellationToken);
        return Json(records);
    }
}
