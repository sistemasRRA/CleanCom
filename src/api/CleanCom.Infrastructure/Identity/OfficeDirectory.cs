using CleanCom.Application.Common;
using CleanCom.Domain.Routing;
using CleanCom.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CleanCom.Infrastructure.Identity;

/// <summary>Addresses as they are; roles, by key or name, to the emails of their active users.</summary>
public class RecipientDirectory(CleanComDbContext db) : IRecipientDirectory
{
    public async Task<IReadOnlyList<string>> EmailsAsync(IReadOnlyCollection<string> recipients, CancellationToken ct)
    {
        var emails = recipients.Where(ChecklistRules.IsEmail).ToList();
        var names = recipients.Where(r => !ChecklistRules.IsEmail(r)).Select(r => r.Trim().ToUpperInvariant()).ToList();
        if (names.Count > 0)
        {
            // Both columns compare without case in SQL Server; the display name allows "Administración" as well.
            var roleIds = await db.Roles
                .Where(r => names.Contains(r.NormalizedName!) || names.Contains(r.DisplayName.ToUpper()))
                .Select(r => r.Id)
                .ToListAsync(ct);
            emails.AddRange(await db.Users
                .Where(u => u.Active && u.Email != null && u.Email != "" && db.UserRoles.Any(ur => ur.UserId == u.Id && roleIds.Contains(ur.RoleId)))
                .Select(u => u.Email!)
                .ToListAsync(ct));
        }
        return emails.Where(ChecklistRules.IsEmail).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public async Task<IReadOnlyDictionary<int, (string Name, string? Email)>> UsersAsync(IReadOnlyCollection<int> userIds, CancellationToken ct) =>
        (await db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id) && u.Active)
            .Select(u => new { u.Id, u.FullName, u.Email }).ToListAsync(ct))
        .ToDictionary(u => u.Id, u => (u.FullName, u.Email is { } e && ChecklistRules.IsEmail(e) ? e : null));
}

public class OfficeWeb(IOptions<WebOptions> options) : IOfficeWeb
{
    public string? Link(string path) =>
        options.Value.Url?.Trim().TrimEnd('/') is { Length: > 0 } url ? $"{url}{path}" : null;
}
