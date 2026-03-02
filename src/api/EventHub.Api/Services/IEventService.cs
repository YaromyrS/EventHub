using EventHub.Shared.DTOs;
using EventHub.Shared.Models;

namespace EventHub.Api.Services;

public interface IEventService
{
    Task<CreateEventResponse> CreateEventAsync(CreateEventRequest request);
    Task<PagedResult<EventResponse>> GetEventsAsync(EventFilterRequest filter);
}
