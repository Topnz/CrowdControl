using CrowdControl.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace CrowdControl.Api.IntegrationTests.Persistence;

/// <summary>
/// Checks the EF Core model against the GR diagram and the migrations. Needs no database:
/// the model is built from the configurations only.
/// </summary>
public class MainDbModelTests
{
    private static MainDbContext CreateContext() => new MainDbContext(
        new DbContextOptionsBuilder<MainDbContext>()
            .UseNpgsql("Host=unused")
            .UseSnakeCaseNamingConvention()
            .Options);

    [Fact]
    public void Migrations_MatchTheModel()
    {
        using MainDbContext db = CreateContext();

        // Fails when a configuration changed without a new migration
        // (dotnet dotnet-ef migrations add <Name> ...)
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public void Model_HasTheTablesOfTheGrDiagram()
    {
        using MainDbContext db = CreateContext();

        IEnumerable<string?> tables = db.Model.GetEntityTypes().Select(type => type.GetTableName()).Order();

        Assert.Equal(
            ["event_perimeters", "events", "history_entries", "organizers", "zone_boundaries", "zone_history_entries", "zones"],
            tables);
    }

    [Theory]
    [InlineData("events", "id")]
    [InlineData("event_perimeters", "event_id,corner_no")]
    [InlineData("zones", "id")]
    [InlineData("zone_boundaries", "zone_id,corner_no")]
    [InlineData("history_entries", "event_id,timestamp")]
    [InlineData("zone_history_entries", "zone_id,timestamp")]
    [InlineData("organizers", "username")]
    public void Table_HasThePrimaryKeyOfTheGrDiagram(string table, string columns)
    {
        using MainDbContext db = CreateContext();
        IEntityType entityType = db.Model.GetEntityTypes().Single(type => type.GetTableName() == table);
        StoreObjectIdentifier storeObject = StoreObjectIdentifier.Table(table);

        IEnumerable<string?> keyColumns = entityType.FindPrimaryKey()!.Properties
            .Select(property => property.GetColumnName(storeObject));

        Assert.Equal(columns.Split(','), keyColumns);
    }
}
