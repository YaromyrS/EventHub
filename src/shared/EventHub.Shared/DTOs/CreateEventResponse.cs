namespace EventHub.Shared.DTOs;

public class CreateEventResponse
{
    public Guid Id { get; set; }
    public string Message { get; set; } = "Event accepted for processing";
}
