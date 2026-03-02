using EventHub.Functions.Data;
using EventHub.Functions.Services;
using EventHub.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace EventHub.Backend.Tests.Functions;

public class EventPersistenceServiceTests
{
    [Fact]
    public async Task SaveEventAsync_ShouldPersistEvent()
    {
        var options = new DbContextOptionsBuilder<EventHubDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var dbContext = new EventHubDbContext(options);

        var loggerMock = new Mock<ILogger<EventPersistenceService>>();
        var service = new EventPersistenceService(dbContext, loggerMock.Object);

        var eventEntity = new Event
        {
            Id = Guid.NewGuid(),
            UserId = "user-2",
            Type = EventType.Purchase,
            Description = "purchase completed",
            CreatedAt = DateTime.UtcNow
        };

        await service.SaveEventAsync(eventEntity);

        var storedEvent = await dbContext.Events.SingleAsync(e => e.Id == eventEntity.Id);
        Assert.Equal(eventEntity.UserId, storedEvent.UserId);
        Assert.Equal(eventEntity.Type, storedEvent.Type);
        Assert.Equal(eventEntity.Description, storedEvent.Description);
    }
}
