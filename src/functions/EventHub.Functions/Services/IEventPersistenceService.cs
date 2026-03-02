using EventHub.Shared.Models;

namespace EventHub.Functions.Services;

public interface IEventPersistenceService
{
    Task SaveEventAsync(Event eventEntity);
}
