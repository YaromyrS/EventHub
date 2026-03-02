using EventHub.Api.Data;
using EventHub.Shared.DTOs;
using EventHub.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EventHub.Api.Services;

public class EventService : IEventService
{
    private readonly EventHubDbContext _dbContext;
    private readonly IServiceBusPublisher _serviceBusPublisher;
    private readonly ILogger<EventService> _logger;

    public EventService(
        EventHubDbContext dbContext,
        IServiceBusPublisher serviceBusPublisher,
        ILogger<EventService> logger)
    {
        _dbContext = dbContext;
        _serviceBusPublisher = serviceBusPublisher;
        _logger = logger;
    }

    public async Task<CreateEventResponse> CreateEventAsync(CreateEventRequest request)
    {
        var eventEntity = new Event
        {
            Id = Guid.NewGuid(),
            UserId = request.UserId.Trim(),
            Type = request.Type!.Value,
            Description = request.Description.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _logger.LogInformation("Publishing event {EventId} of type {EventType} for user {UserId}",
            eventEntity.Id, eventEntity.Type, eventEntity.UserId);

        await _serviceBusPublisher.PublishEventAsync(eventEntity);

        return new CreateEventResponse
        {
            Id = eventEntity.Id,
            Message = "Event accepted for processing"
        };
    }

    public async Task<PagedResult<EventResponse>> GetEventsAsync(EventFilterRequest filter)
    {
        var query = _dbContext.Events.AsNoTracking().AsQueryable();

        // Apply filters
        if (filter.Type.HasValue)
        {
            query = query.Where(e => e.Type == filter.Type.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.UserId))
        {
            query = query.Where(e => e.UserId == filter.UserId);
        }

        if (filter.FromDate.HasValue)
        {
            query = query.Where(e => e.CreatedAt >= filter.FromDate.Value);
        }

        if (filter.ToDate.HasValue)
        {
            query = query.Where(e => e.CreatedAt <= filter.ToDate.Value);
        }

        // Get total count before pagination
        var totalCount = await query.CountAsync();

        // Apply sorting
        query = ApplySorting(query, filter.SortBy, filter.SortDescending);

        // Apply pagination
        var pageSize = Math.Min(filter.PageSize, 100);
        var page = Math.Max(filter.Page, 1);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EventResponse
            {
                Id = e.Id,
                UserId = e.UserId,
                Type = e.Type,
                Description = e.Description,
                CreatedAt = e.CreatedAt
            })
            .ToListAsync();

        return new PagedResult<EventResponse>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
    }

    private static IQueryable<Event> ApplySorting(
        IQueryable<Event> query, string? sortBy, bool sortDescending)
    {
        return sortBy?.ToLowerInvariant() switch
        {
            "type" => sortDescending
                ? query.OrderByDescending(e => e.Type)
                : query.OrderBy(e => e.Type),
            "userid" => sortDescending
                ? query.OrderByDescending(e => e.UserId)
                : query.OrderBy(e => e.UserId),
            _ => sortDescending
                ? query.OrderByDescending(e => e.CreatedAt)
                : query.OrderBy(e => e.CreatedAt)
        };
    }
}
