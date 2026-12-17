using CleanCom.Application.Access;
using CleanCom.Application.Common;
using CleanCom.Application.Operations;
using CleanCom.Domain.Access;
using CleanCom.Domain.Common;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Time;
using CleanCom.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace CleanCom.Infrastructure.Identity;

/// <summary>The office web, for links that go out by email (Web__Url, for example https://oficina.cleancom.mx).</summary>
public class WebOptions
{
    public string? Url { get; set; }
}

public class PasswordResetService(
    UserManager<User> users,
    CleanComDbContext db,
    IBusinessClock clock,
    ISettingService settings,
    IEmailSender email,
    IOptions<WebOptions> web,
    IValidator<ForgotPasswordRequest> forgotValidator,
    IValidator<ResetForgottenPasswordRequest> resetValidator,
    ILogger<PasswordResetService> logger) : IPasswordResetService
{
    /// <summary>The page of the office web that opens the link.</summary>
    public const string ResetPath = "/restablecer-contrasena";

    public async Task RequestAsync(ForgotPasswordRequest request, CancellationToken ct)
    {
        await forgotValidator.ValidateAndThrowAsync(request, ct);
        var name = request.UserName.Trim();
        var byName = users.NormalizeName(name);
        var byEmail = name.Contains('@') ? users.NormalizeEmail(name) : null;
        // The email is not unique: every user with that email gets the link for their own user name.
        var candidates = await db.Users
            .Where(u => u.Active && u.Email != null && u.Email != "" && (u.NormalizedUserName == byName || (byEmail != null && u.NormalizedEmail == byEmail)))
            .ToListAsync(ct);
        if (candidates.Count == 0)
        {
            logger.LogInformation("Password reset asked for an unknown user or one without email");
            return;
        }

        var now = clock.UtcNow;
        var minutes = await settings.GetIntegerAsync(SettingKeys.PasswordResetMinutes, ct);
        var perHour = await settings.GetIntegerAsync(SettingKeys.PasswordResetsPerHour, ct);
        foreach (var user in candidates)
        {
            // The invitado signs in with a code to the phone, never with a password.
            if (await users.IsInRoleAsync(user, Roles.Invitado))
            {
                continue;
            }
            var recent = await db.PasswordResets.Where(p => p.UserId == user.Id && p.CreatedAt > now.AddHours(-1)).ToListAsync(ct);
            if (!PasswordResets.CanSend(recent.Count, perHour))
            {
                logger.LogWarning("Password reset for user {UserId} not sent: {Count} links in the last hour", user.Id, recent.Count);
                continue;
            }

            // Only the newest link works.
            await CloseOpenAsync(user.Id, now, ct);
            var token = PasswordResets.GenerateToken();
            db.PasswordResets.Add(new PasswordReset
            {
                UserId = user.Id,
                TokenHash = PasswordResets.Hash(token),
                ExpiresAt = now.AddMinutes(minutes),
                CreatedAt = now,
            });
            await db.SaveChangesAsync(ct);

            var result = await email.SendAsync(Message(user, Link(token), minutes), ct);
            if (!result.Sent && !email.TestMode)
            {
                logger.LogWarning("Password reset email for user {UserId} not sent: {Detail}", user.Id, result.Detail);
            }
        }
    }

    public async Task ResetAsync(ResetForgottenPasswordRequest request, CancellationToken ct)
    {
        await resetValidator.ValidateAndThrowAsync(request, ct);
        var now = clock.UtcNow;
        var hash = PasswordResets.Hash(request.Token);
        var reset = await db.PasswordResets.FirstOrDefaultAsync(p => p.TokenHash == hash, ct);
        PasswordResets.EnsureUsable(reset, now);
        var user = await users.FindByIdAsync(reset!.UserId.ToString());
        if (user is null || !user.Active)
        {
            throw new DomainException(PasswordResets.NotValid);
        }

        // Checked before removing the old password, so a password the rules reject leaves the user as it was.
        foreach (var validator in users.PasswordValidators)
        {
            IdentityErrors.ThrowIfFailed(await validator.ValidateAsync(users, user, request.NewPassword));
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        IdentityErrors.ThrowIfFailed(await users.RemovePasswordAsync(user));
        IdentityErrors.ThrowIfFailed(await users.AddPasswordAsync(user, request.NewPassword));
        // The user chose it, so it is not a temporary password to change on the next sign-in.
        user.MustChangePassword = false;
        IdentityErrors.ThrowIfFailed(await users.UpdateAsync(user));
        await users.SetLockoutEndDateAsync(user, null);
        await users.ResetAccessFailedCountAsync(user);
        await CloseOpenAsync(user.Id, now, ct);
        await db.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
        await transaction.CommitAsync(ct);
        logger.LogInformation("Password of user {UserId} reset with an email link", user.Id);
    }

    private Task CloseOpenAsync(int userId, DateTimeOffset now, CancellationToken ct) =>
        db.PasswordResets
            .Where(p => p.UserId == userId && p.ClosedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.ClosedAt, now), ct);

    private string Link(string token)
    {
        var url = web.Value.Url?.Trim().TrimEnd('/');
        if (string.IsNullOrEmpty(url))
        {
            logger.LogWarning("Web:Url is not set: the password reset link has no address of the office web");
        }
        return $"{url}{ResetPath}?token={token}";
    }

    /// <summary>The email, in Spanish; plain text like every email of the system.</summary>
    public static EmailMessage Message(User user, string link, int minutes)
    {
        var firstName = user.FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? user.UserName;
        return new EmailMessage(
            [user.Email!],
            "Restablece tu contraseña de CleanCom",
            $"""
            Hola {firstName}:

            Pediste restablecer la contraseña de tu usuario {user.UserName} en CleanCom.

            Abre esta liga para crear una nueva. Vale {minutes} minutos y sirve una sola vez:
            {link}

            Si no fuiste tú, ignora este correo: tu contraseña no cambia.
            """,
            new EmailAction("Crear contraseña nueva", link));
    }
}
