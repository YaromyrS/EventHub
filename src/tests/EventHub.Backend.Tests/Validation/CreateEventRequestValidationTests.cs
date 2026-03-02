using System.ComponentModel.DataAnnotations;
using EventHub.Shared.DTOs;
using EventHub.Shared.Models;

namespace EventHub.Backend.Tests.Validation;

public class CreateEventRequestValidationTests
{
    [Fact]
    public void MissingType_ShouldFailValidation()
    {
        var request = new CreateEventRequest
        {
            UserId = "user-1",
            Type = null,
            Description = "valid description"
        };

        var validationResults = Validate(request);

        Assert.Contains(validationResults, result =>
            result.MemberNames.Contains(nameof(CreateEventRequest.Type)));
    }

    [Theory]
    [InlineData("   ", "valid")]
    [InlineData("valid", "   ")]
    public void WhitespaceOnlyFields_ShouldFailValidation(string userId, string description)
    {
        var request = new CreateEventRequest
        {
            UserId = userId,
            Type = EventType.Click,
            Description = description
        };

        var validationResults = Validate(request);

        Assert.NotEmpty(validationResults);
    }

    private static List<ValidationResult> Validate(CreateEventRequest request)
    {
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(request, context, results, validateAllProperties: true);
        return results;
    }
}
