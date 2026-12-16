using CleanCom.Application.Common;
using CleanCom.Domain.Time;
using CleanCom.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Infrastructure.Identity;

/// <summary>The invitados' users: read their state and block or unblock their access from the CRM.</summary>
public class InvitadoAccounts(CleanComDbContext db, IBusinessClock clock) : IInvitadoAccounts
{
    public async Task<IReadOnlyDictionary<int, AppUserInfo>> InfoAsync(IReadOnlyCollection<int> userIds, CancellationToken ct) =>
        userIds.Count == 0
            ? new Dictionary<int, AppUserInfo>()
            : await db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => new AppUserInfo(u.Active, u.LastAccess), ct);

    public async Task<IReadOnlyList<int>> BlockedUserIdsAsync(CancellationToken ct) =>
        await db.Users.AsNoTracking().Where(u => !u.Active).Select(u => u.Id).ToListAsync(ct);

    public async Task SetActiveAsync(int userId, bool active, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("La cuenta de la app no existe.");
        user.Active = active;
        if (!active)
        {
            // The app cannot renew its session; the access token it holds ends in minutes.
            var now = clock.UtcNow;
            await db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task AnonymizeAsync(int userId, IReadOnlyCollection<string> phones, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new NotFoundException("La cuenta de la app no existe.");
        // A user name nobody signs in with: the phone can sign up again as a new invitado.
        user.UserName = $"eliminado{user.Id}";
        user.NormalizedUserName = user.UserName.ToUpperInvariant();
        user.FullName = Domain.People.AccountDeletion.DeletedName;
        user.Email = null;
        user.NormalizedEmail = null;
        user.PhoneNumber = null;
        user.PinHash = null;
        user.PinFailedCount = 0;
        user.PhotoPath = null;
        user.Active = false;
        await db.SaveChangesAsync(ct);

        var now = clock.UtcNow;
        await db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
        await db.AccessCodes.Where(c => phones.Contains(c.Phone)).ExecuteUpdateAsync(s => s.SetProperty(c => c.Phone, ""), ct);
    }
}
