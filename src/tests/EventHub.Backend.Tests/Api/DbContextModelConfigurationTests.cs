using EventHub.Api.Data;
using EventHub.Shared.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace EventHub.Backend.Tests.Api;

public class DbContextModelConfigurationTests
{
    [Fact]
    public void EventEntity_ShouldConfigureSqlDefaults_ForIdAndCreatedAt()
    {
        var options = new DbContextOptionsBuilder<EventHubDbContext>()
            .UseSqlServer("Server=(localdb)\\mssqllocaldb;Database=EventHubDb_Test;Trusted_Connection=True;TrustServerCertificate=True;")
            .Options;

        using var dbContext = new EventHubDbContext(options);

        var entityType = dbContext.Model.FindEntityType(typeof(Event));
        Assert.NotNull(entityType);

        var idProperty = entityType!.FindProperty(nameof(Event.Id));
        var createdAtProperty = entityType.FindProperty(nameof(Event.CreatedAt));

        Assert.NotNull(idProperty);
        Assert.NotNull(createdAtProperty);
        Assert.Equal("NEWID()", idProperty!.GetDefaultValueSql());
        Assert.Equal("GETUTCDATE()", createdAtProperty!.GetDefaultValueSql());
        Assert.Equal(ValueGenerated.OnAdd, idProperty.ValueGenerated);
        Assert.Equal(ValueGenerated.OnAdd, createdAtProperty.ValueGenerated);
    }
}
