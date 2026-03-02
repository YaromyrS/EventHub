using EventHub.Shared.Models;

namespace EventHub.Api.Services;

public interface IServiceBusPublisher
{
    Task PublishEventAsync(Event eventEntity);
}
