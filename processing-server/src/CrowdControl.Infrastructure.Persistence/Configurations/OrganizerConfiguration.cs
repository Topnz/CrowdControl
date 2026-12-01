using CrowdControl.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CrowdControl.Infrastructure.Persistence.Configurations;

/// <summary>
/// Table <c>organizers</c>. Not seeded yet: the account is created with a hashed password from
/// configuration, never from the repository (CLAUDE.md §9).
/// </summary>
public class OrganizerConfiguration : IEntityTypeConfiguration<Organizer>
{
    public void Configure(EntityTypeBuilder<Organizer> builder)
    {
        builder.ToTable("organizers");
        builder.HasKey(organizer => organizer.Username);
        builder.Property(organizer => organizer.PasswordHash).IsRequired();
    }
}
