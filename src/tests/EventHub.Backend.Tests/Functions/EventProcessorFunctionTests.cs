using System.Text;
using Azure.Messaging.ServiceBus;
using EventHub.Functions.Functions;
using EventHub.Functions.Services;
using EventHub.Shared.Models;
using Microsoft.Extensions.Logging;
using Moq;

namespace EventHub.Backend.Tests.Functions;

public class EventProcessorFunctionTests
{
    [Fact]
    public async Task Run_WhenMessageIsValid_ShouldPersistEvent()
    {
        var persistenceMock = new Mock<IEventPersistenceService>();
        Event? persisted = null;

        persistenceMock
            .Setup(service => service.SaveEventAsync(It.IsAny<Event>()))
            .Callback<Event>(eventEntity => persisted = eventEntity)
            .Returns(Task.CompletedTask);

        var loggerMock = new Mock<ILogger<EventProcessorFunction>>();
        var function = new EventProcessorFunction(persistenceMock.Object, loggerMock.Object);

        var message = CreateMessage("""
            {
              "id": "fd6f5056-e4bb-4ecf-b398-afb3cd192dad",
              "userId": "user-1",
                            "type": 1,
              "description": "clicked",
              "createdAt": "2026-03-02T12:00:00Z"
            }
            """);

        await function.Run(message, null!);

        persistenceMock.Verify(service => service.SaveEventAsync(It.IsAny<Event>()), Times.Once);
        Assert.NotNull(persisted);
        Assert.Equal("user-1", persisted!.UserId);
        Assert.Equal(EventType.Click, persisted.Type);
    }

    [Fact]
    public async Task Run_WhenBodyIsNullJson_ShouldThrowInvalidOperationException()
    {
        var persistenceMock = new Mock<IEventPersistenceService>();
        var loggerMock = new Mock<ILogger<EventProcessorFunction>>();
        var function = new EventProcessorFunction(persistenceMock.Object, loggerMock.Object);

        var message = CreateMessage("null");

        await Assert.ThrowsAsync<InvalidOperationException>(() => function.Run(message, null!));
        persistenceMock.Verify(service => service.SaveEventAsync(It.IsAny<Event>()), Times.Never);
    }

    [Fact]
    public async Task Run_WhenBodyIsInvalidJson_ShouldRethrowJsonException()
    {
        var persistenceMock = new Mock<IEventPersistenceService>();
        var loggerMock = new Mock<ILogger<EventProcessorFunction>>();
        var function = new EventProcessorFunction(persistenceMock.Object, loggerMock.Object);

        var message = CreateMessage("{ invalid-json }");

        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => function.Run(message, null!));
        persistenceMock.Verify(service => service.SaveEventAsync(It.IsAny<Event>()), Times.Never);
    }

    [Fact]
    public async Task Run_WhenPersistenceFails_ShouldRethrow()
    {
        var persistenceMock = new Mock<IEventPersistenceService>();
        persistenceMock
            .Setup(service => service.SaveEventAsync(It.IsAny<Event>()))
            .ThrowsAsync(new Exception("db failure"));

        var loggerMock = new Mock<ILogger<EventProcessorFunction>>();
        var function = new EventProcessorFunction(persistenceMock.Object, loggerMock.Object);

        var message = CreateMessage("""
            {
              "id": "fd6f5056-e4bb-4ecf-b398-afb3cd192dad",
              "userId": "user-2",
                            "type": 2,
              "description": "purchased",
              "createdAt": "2026-03-02T12:00:00Z"
            }
            """);

        await Assert.ThrowsAsync<Exception>(() => function.Run(message, null!));
    }

    private static ServiceBusReceivedMessage CreateMessage(string body)
    {
        return ServiceBusModelFactory.ServiceBusReceivedMessage(
            body: BinaryData.FromBytes(Encoding.UTF8.GetBytes(body)),
            messageId: Guid.NewGuid().ToString());
    }
}
