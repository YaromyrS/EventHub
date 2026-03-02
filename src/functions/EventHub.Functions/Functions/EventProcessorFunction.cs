using System.Text.Json;
using Azure.Messaging.ServiceBus;
using EventHub.Functions.Services;
using EventHub.Shared.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace EventHub.Functions.Functions;

public class EventProcessorFunction
{
    private readonly IEventPersistenceService _persistenceService;
    private readonly ILogger<EventProcessorFunction> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public EventProcessorFunction(
        IEventPersistenceService persistenceService,
        ILogger<EventProcessorFunction> logger)
    {
        _persistenceService = persistenceService;
        _logger = logger;
    }

    [Function("EventProcessor")]
    public async Task Run(
        [ServiceBusTrigger("events", Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage message,
        FunctionContext context)
    {
        _logger.LogInformation("Processing event message {MessageId}", message.MessageId);

        try
        {
            var eventEntity = JsonSerializer.Deserialize<Event>(message.Body.ToString(), JsonOptions);

            if (eventEntity == null)
            {
                _logger.LogError("Failed to deserialize event message {MessageId}: deserialized to null",
                    message.MessageId);
                throw new InvalidOperationException($"Failed to deserialize event message {message.MessageId}");
            }

            await _persistenceService.SaveEventAsync(eventEntity);

            _logger.LogInformation("Successfully processed event {EventId} (MessageId: {MessageId})",
                eventEntity.Id, message.MessageId);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "JSON deserialization failed for message {MessageId}. Body: {Body}",
                message.MessageId, message.Body.ToString());
            throw; // Re-throw to trigger dead-letter after max retries
        }
        catch (Exception ex) when (ex is not InvalidOperationException)
        {
            _logger.LogError(ex, "Error processing event message {MessageId}", message.MessageId);
            throw; // Re-throw to trigger retry / dead-letter
        }
    }
}
