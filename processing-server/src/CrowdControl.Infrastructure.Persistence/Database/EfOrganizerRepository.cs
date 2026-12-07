using CrowdControl.Application.SignIn;
using CrowdControl.Domain;
using Microsoft.EntityFrameworkCore;

namespace CrowdControl.Infrastructure.Persistence.Database;

public class EfOrganizerRepository(MainDbContext db) : IOrganizerRepository
{
    public async Task<Organizer?> GetByUsernameAsync(string username,
        CancellationToken ct)
    {
        var organizer = await db.Organizers.AsNoTracking()
            .SingleOrDefaultAsync(
                o => o.Username.ToLower() == username.ToLower(), ct);

        return organizer;
    }

    public async Task AddAsync(Organizer organizer, CancellationToken ct)
    {
        db.Organizers.Add(organizer);
        await db.SaveChangesAsync(ct);
    }
}
