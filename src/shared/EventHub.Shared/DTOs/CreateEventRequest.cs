using System.ComponentModel.DataAnnotations;
using EventHub.Shared.Models;

namespace EventHub.Shared.DTOs;

public class CreateEventRequest
{
    [Required(ErrorMessage = "UserId is required.")]
    [RegularExpression(@".*\S.*", ErrorMessage = "UserId must not be empty or whitespace.")]
    [StringLength(200, ErrorMessage = "UserId must not exceed 200 characters.")]
    public string UserId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Type is required.")]
    [EnumDataType(typeof(EventType), ErrorMessage = "Type must be PageView, Click, or Purchase.")]
    public EventType? Type { get; set; }

    [Required(ErrorMessage = "Description is required.")]
    [RegularExpression(@".*\S.*", ErrorMessage = "Description must not be empty or whitespace.")]
    [StringLength(2000, ErrorMessage = "Description must not exceed 2000 characters.")]
    public string Description { get; set; } = string.Empty;
}
