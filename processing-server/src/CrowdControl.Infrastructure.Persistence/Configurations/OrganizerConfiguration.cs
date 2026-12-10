using CrowdControl.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CrowdControl.Infrastructure.Persistence.Configurations;

/// <summary>
/// Table <c>organizers</c>. Not seeded with demo data: the account is created at startup with a
/// hashed password from configuration, never from the repository (OrganizerAccountSeeder, CLAUDE.md §9.15).
/// </summary>
public class OrganizerConfiguration : IEntityTypeConfiguration<Organizer>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Organizer> builder)
    {
        builder.ToTable("organizers");
        builder.HasKey(organizer => organizer.Username);
        builder.Property(organizer => organizer.PasswordHash).IsRequired();
    }
}
