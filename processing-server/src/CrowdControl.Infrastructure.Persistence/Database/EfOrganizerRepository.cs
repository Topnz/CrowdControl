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

    public async Task UpdateAsync(Organizer organizer, CancellationToken ct)
    {
        // GetByUsernameAsync does not track, so load the stored row and copy the values onto it;
        // this also works if the context already tracks an account with that username (the key)
        Organizer stored = await db.Organizers.SingleOrDefaultAsync(o => o.Username == organizer.Username, ct)
            ?? throw new InvalidOperationException($"The organizer '{organizer.Username}' does not exist.");

        db.Entry(stored).CurrentValues.SetValues(organizer);
        await db.SaveChangesAsync(ct);
    }
}
