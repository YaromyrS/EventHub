using System.Text.Json;
using Azure.Messaging.ServiceBus;
using EventHub.Shared.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace EventHub.Api.Services;

public class ServiceBusPublisher : IServiceBusPublisher, IAsyncDisposable
{
    private readonly ServiceBusClient _client;
    private readonly ServiceBusSender _sender;
    private readonly ILogger<ServiceBusPublisher> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ServiceBusPublisher(IConfiguration configuration, ILogger<ServiceBusPublisher> logger)
    {
        _logger = logger;

        var connectionString = configuration["ServiceBus:ConnectionString"]
            ?? throw new InvalidOperationException("ServiceBus:ConnectionString is not configured.");
        var queueName = configuration["ServiceBus:QueueName"] ?? "events";

        _client = new ServiceBusClient(connectionString);
        _sender = _client.CreateSender(queueName);
    }

    public async Task PublishEventAsync(Event eventEntity)
    {
        var json = JsonSerializer.Serialize(eventEntity, JsonOptions);
        var message = new ServiceBusMessage(json)
        {
            ContentType = "application/json",
            MessageId = eventEntity.Id.ToString(),
            Subject = eventEntity.Type.ToString()
        };

        await _sender.SendMessageAsync(message);

        _logger.LogInformation("Published event {EventId} to Service Bus queue", eventEntity.Id);
    }

    public async ValueTask DisposeAsync()
    {
        await _sender.DisposeAsync();
        await _client.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}
