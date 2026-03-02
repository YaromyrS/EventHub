using EventHub.Api.Services;
using EventHub.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;
    private readonly ILogger<EventsController> _logger;

    public EventsController(IEventService eventService, ILogger<EventsController> logger)
    {
        _eventService = eventService;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new event and publishes it to Service Bus for processing.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(CreateEventResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateEvent([FromBody] CreateEventRequest request)
    {
        var response = await _eventService.CreateEventAsync(request);

        _logger.LogInformation("Event {EventId} accepted for processing", response.Id);

        return Accepted(response);
    }

    /// <summary>
    /// Retrieves a paginated, filterable list of events.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<EventResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetEvents([FromQuery] EventFilterRequest filter)
    {
        var result = await _eventService.GetEventsAsync(filter);
        return Ok(result);
    }
}
