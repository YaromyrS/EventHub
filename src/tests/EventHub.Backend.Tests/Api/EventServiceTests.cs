using EventHub.Api.Data;
using EventHub.Api.Services;
using EventHub.Shared.DTOs;
using EventHub.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace EventHub.Backend.Tests.Api;

public class EventServiceTests
{
    [Fact]
    public async Task CreateEventAsync_ShouldGenerateMetadataAndPublish()
    {
        var options = new DbContextOptionsBuilder<EventHubDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var dbContext = new EventHubDbContext(options);

        var publisherMock = new Mock<IServiceBusPublisher>();
        Event? publishedEvent = null;
        publisherMock
            .Setup(publisher => publisher.PublishEventAsync(It.IsAny<Event>()))
            .Callback<Event>(e => publishedEvent = e)
            .Returns(Task.CompletedTask);

        var loggerMock = new Mock<ILogger<EventService>>();

        var service = new EventService(dbContext, publisherMock.Object, loggerMock.Object);

        var request = new CreateEventRequest
        {
            UserId = " user-1 ",
            Type = EventType.Click,
            Description = " click action "
        };

        var response = await service.CreateEventAsync(request);

        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal("Event accepted for processing", response.Message);
        Assert.NotNull(publishedEvent);
        Assert.Equal(response.Id, publishedEvent!.Id);
        Assert.Equal(EventType.Click, publishedEvent.Type);
        Assert.Equal("user-1", publishedEvent.UserId);
        Assert.Equal("click action", publishedEvent.Description);
        Assert.True((DateTime.UtcNow - publishedEvent.CreatedAt).TotalSeconds < 10);

        publisherMock.Verify(publisher => publisher.PublishEventAsync(It.IsAny<Event>()), Times.Once);
    }

    [Fact]
    public async Task GetEventsAsync_ShouldApplyAllFiltersAndPagination()
    {
        var options = new DbContextOptionsBuilder<EventHubDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var dbContext = new EventHubDbContext(options);
        await SeedEvents(dbContext);

        var service = CreateService(dbContext);

        var filter = new EventFilterRequest
        {
            Type = EventType.Click,
            UserId = "user-1",
            FromDate = new DateTime(2026, 03, 02, 10, 0, 0, DateTimeKind.Utc),
            ToDate = new DateTime(2026, 03, 02, 13, 0, 0, DateTimeKind.Utc),
            Page = 1,
            PageSize = 10,
            SortBy = "createdAt",
            SortDescending = true
        };

        var result = await service.GetEventsAsync(filter);

        Assert.Equal(2, result.TotalCount);
        Assert.Equal(2, result.Items.Count);
        Assert.All(result.Items, item =>
        {
            Assert.Equal(EventType.Click, item.Type);
            Assert.Equal("user-1", item.UserId);
        });
        Assert.True(result.Items[0].CreatedAt >= result.Items[1].CreatedAt);
    }

    [Fact]
    public async Task GetEventsAsync_ShouldSortByTypeAscending_WhenRequested()
    {
        var options = new DbContextOptionsBuilder<EventHubDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var dbContext = new EventHubDbContext(options);
        await SeedEvents(dbContext);

        var service = CreateService(dbContext);

        var result = await service.GetEventsAsync(new EventFilterRequest
        {
            SortBy = "type",
            SortDescending = false,
            Page = 1,
            PageSize = 10
        });

        Assert.Equal(4, result.TotalCount);
        Assert.Equal(4, result.Items.Count);
        Assert.Equal(EventType.PageView, result.Items[0].Type);
        Assert.Equal(EventType.Click, result.Items[2].Type);
        Assert.Equal(EventType.Purchase, result.Items[3].Type);
    }

    [Fact]
    public async Task GetEventsAsync_ShouldSortByUserIdDescending_WhenRequested()
    {
        var options = new DbContextOptionsBuilder<EventHubDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var dbContext = new EventHubDbContext(options);
        await SeedEvents(dbContext);

        var service = CreateService(dbContext);

        var result = await service.GetEventsAsync(new EventFilterRequest
        {
            SortBy = "userId",
            SortDescending = true,
            Page = 1,
            PageSize = 10
        });

        Assert.Equal(4, result.TotalCount);
        Assert.Equal("user-3", result.Items[0].UserId);
        Assert.Equal("user-1", result.Items[^1].UserId);
    }

    [Fact]
    public async Task GetEventsAsync_ShouldReturnPagedResult_ForGivenPageSettings()
    {
        var options = new DbContextOptionsBuilder<EventHubDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var dbContext = new EventHubDbContext(options);
        await SeedEvents(dbContext);

        var service = CreateService(dbContext);

        var result = await service.GetEventsAsync(new EventFilterRequest
        {
            Page = 2,
            PageSize = 2,
            SortBy = "createdAt",
            SortDescending = false
        });

        Assert.Equal(2, result.Page);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(2, result.Items.Count);
    }

    private static EventService CreateService(EventHubDbContext dbContext)
    {
        var publisherMock = new Mock<IServiceBusPublisher>();
        var loggerMock = new Mock<ILogger<EventService>>();
        return new EventService(dbContext, publisherMock.Object, loggerMock.Object);
    }

    private static async Task SeedEvents(EventHubDbContext dbContext)
    {
        dbContext.Events.AddRange(
            new Event
            {
                Id = Guid.NewGuid(),
                UserId = "user-1",
                Type = EventType.Click,
                Description = "clicked first",
                CreatedAt = new DateTime(2026, 03, 02, 10, 0, 0, DateTimeKind.Utc)
            },
            new Event
            {
                Id = Guid.NewGuid(),
                UserId = "user-1",
                Type = EventType.Click,
                Description = "clicked second",
                CreatedAt = new DateTime(2026, 03, 02, 12, 0, 0, DateTimeKind.Utc)
            },
            new Event
            {
                Id = Guid.NewGuid(),
                UserId = "user-2",
                Type = EventType.PageView,
                Description = "viewed page",
                CreatedAt = new DateTime(2026, 03, 02, 9, 0, 0, DateTimeKind.Utc)
            },
            new Event
            {
                Id = Guid.NewGuid(),
                UserId = "user-3",
                Type = EventType.Purchase,
                Description = "purchased item",
                CreatedAt = new DateTime(2026, 03, 02, 13, 0, 0, DateTimeKind.Utc)
            });

        await dbContext.SaveChangesAsync();
    }

}
