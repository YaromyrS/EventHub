using EventHub.Functions.Data;
using EventHub.Shared.Models;
using Microsoft.Extensions.Logging;

namespace EventHub.Functions.Services;

public class EventPersistenceService : IEventPersistenceService
{
    private readonly EventHubDbContext _dbContext;
    private readonly ILogger<EventPersistenceService> _logger;

    public EventPersistenceService(EventHubDbContext dbContext, ILogger<EventPersistenceService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task SaveEventAsync(Event eventEntity)
    {
        _dbContext.Events.Add(eventEntity);
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Event {EventId} of type {EventType} persisted to database",
            eventEntity.Id, eventEntity.Type);
    }
}
