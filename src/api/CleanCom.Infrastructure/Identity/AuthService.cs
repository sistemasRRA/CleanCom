using CleanCom.Application.Access;
using CleanCom.Application.Common;
using CleanCom.Application.Operations;
using CleanCom.Domain.Operations;
using CleanCom.Domain.People;
using CleanCom.Domain.Access;
using CleanCom.Domain.Common;
using CleanCom.Domain.Time;
using CleanCom.Infrastructure.Persistence;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Infrastructure.Identity;

public class AuthService(
    UserManager<User> users,
    CleanComDbContext db,
    TokenService tokens,
    IPermissionStore permissionStore,
    IBusinessClock clock,
    IValidator<LoginRequest> loginValidator,
    IValidator<ChangePasswordRequest> changeValidator,
    IValidator<SendCodeRequest> sendCodeValidator,
    IValidator<VerifyCodeRequest> verifyCodeValidator,
    IValidator<PinLoginRequest> pinLoginValidator,
    IValidator<SavePinRequest> savePinValidator,
    IValidator<CheckPinRequest> checkPinValidator,
    ISettingService settings,
    IAccessCodeSender codeSender) : IAuthService
{
    private const string InvalidCredentials = "Usuario o contraseña incorrectos.";
    private const string SessionExpired = "La sesión expiró. Inicia sesión de nuevo.";

    /// <summary>
    /// A used refresh token that comes back this soon is taken as an app that lost the answer (closed while refreshing),
    /// not as a stolen token: only that session ends, the user's other devices keep theirs.
    /// </summary>
    private static readonly TimeSpan ReuseGrace = TimeSpan.FromMinutes(1);

    public async Task<SessionDto> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);
        var name = request.UserName.Trim();
        var user = await users.FindByNameAsync(name)
            ?? (name.Contains('@') ? await users.FindByEmailAsync(name) : null);

        if (user is null || !user.Active)
        {
            throw new UnauthorizedException(InvalidCredentials);
        }
        if (await users.IsLockedOutAsync(user))
        {
            throw new UnauthorizedException("La cuenta está bloqueada por varios intentos fallidos. Intenta de nuevo en unos minutos.");
        }
        if (!await users.CheckPasswordAsync(user, request.Password))
        {
            await users.AccessFailedAsync(user);
            throw new UnauthorizedException(InvalidCredentials);
        }

        await users.ResetAccessFailedCountAsync(user);
        user.LastAccess = clock.UtcNow;
        await users.UpdateAsync(user);
        return await IssueSessionAsync(user, ct);
    }

    public async Task<SessionDto> RefreshAsync(RefreshSessionRequest request, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var hash = TokenService.Hash(request.RefreshToken ?? "");
        var row = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct)
            ?? throw new UnauthorizedException(SessionExpired);

        if (row.RevokedAt is { } revokedAt)
        {
            // An already used token arrives again: it may have been stolen. Every session of the user is closed.
            if (now - revokedAt > ReuseGrace)
            {
                await RevokeAllAsync(row.UserId, ct);
            }
            throw new UnauthorizedException(SessionExpired);
        }
        if (row.ExpiresAt <= now)
        {
            throw new UnauthorizedException(SessionExpired);
        }

        row.RevokedAt = now;
        var user = await users.FindByIdAsync(row.UserId.ToString());
        if (user is null || !user.Active)
        {
            await db.SaveChangesAsync(ct);
            throw new UnauthorizedException(SessionExpired);
        }
        return await IssueSessionAsync(user, ct);
    }

    public async Task LogoutAsync(RefreshSessionRequest request, CancellationToken ct)
    {
        var hash = TokenService.Hash(request.RefreshToken ?? "");
        var row = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevokedAt == null, ct);
        if (row is not null)
        {
            row.RevokedAt = clock.UtcNow;
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task<SessionDto> ChangePasswordAsync(int userId, ChangePasswordRequest request, CancellationToken ct)
    {
        await changeValidator.ValidateAndThrowAsync(request, ct);
        var user = await users.FindByIdAsync(userId.ToString())
            ?? throw new UnauthorizedException(SessionExpired);

        var result = await users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        IdentityErrors.ThrowIfFailed(result);

        user.MustChangePassword = false;
        await users.UpdateAsync(user);
        await RevokeAllAsync(user.Id, ct);
        return await IssueSessionAsync(user, ct);
    }

    public async Task<SessionUserDto> GetUserAsync(int userId, CancellationToken ct)
    {
        var user = await users.FindByIdAsync(userId.ToString())
            ?? throw new NotFoundException("El usuario no existe.");
        var (role, roleName, permissions) = await RoleAndPermissionsAsync(user, ct);
        return ToSessionUser(user, role, roleName, permissions);
    }

    public async Task<CodeSentDto> SendCodeAsync(SendCodeRequest request, CancellationToken ct)
    {
        await sendCodeValidator.ValidateAndThrowAsync(request, ct);
        var phone = Phones.Normalize(request.Phone);
        var now = clock.UtcNow;
        var minutes = await settings.GetIntegerAsync(SettingKeys.AccessCodeMinutes, ct);
        var resendSeconds = await settings.GetIntegerAsync(SettingKeys.AccessCodeResendSeconds, ct);

        var recent = await db.AccessCodes.Where(c => c.Phone == phone && c.CreatedAt > now.AddHours(-1)).ToListAsync(ct);
        AccessCodes.EnsureCanSend(recent.Select(c => c.CreatedAt).ToList(), now, resendSeconds,
            await settings.GetIntegerAsync(SettingKeys.AccessCodesPerHour, ct));

        // Only the newest code works.
        foreach (var open in recent.Where(c => c.ClosedAt is null))
        {
            open.ClosedAt = now;
        }
        var code = AccessCodes.Generate();
        db.AccessCodes.Add(new AccessCode
        {
            Phone = phone,
            CodeHash = AccessCodes.Hash(phone, code),
            ExpiresAt = now.AddMinutes(minutes),
            CreatedAt = now,
        });
        await db.SaveChangesAsync(ct);
        await codeSender.SendAsync(phone, code, minutes, ct);
        return new CodeSentDto(AccessCodes.Mask(phone), minutes, resendSeconds);
    }

    public async Task<InvitadoSessionDto> VerifyCodeAsync(VerifyCodeRequest request, CancellationToken ct)
    {
        await verifyCodeValidator.ValidateAndThrowAsync(request, ct);
        var phone = Phones.Normalize(request.Phone);
        var now = clock.UtcNow;
        var open = await db.AccessCodes.Where(c => c.Phone == phone && c.ClosedAt == null)
            .OrderByDescending(c => c.CreatedAt).FirstOrDefaultAsync(ct);
        try
        {
            AccessCodes.Verify(open, phone, request.Code, now, await settings.GetIntegerAsync(SettingKeys.AccessCodeAttempts, ct));
        }
        finally
        {
            // The attempt counts even when the code is wrong.
            await db.SaveChangesAsync(ct);
        }

        // The phone links to its invitado in the CRM; otherwise a new one is created with source "App".
        var invitado = await db.Invitados.FirstOrDefaultAsync(i => i.WhatsAppPhone == phone && i.Active, ct);
        var isNew = invitado is null;
        if (invitado is null)
        {
            invitado = new Invitado
            {
                // The app asks the name right away; until then the office sees who it is by the phone.
                Name = $"Invitado {phone[6..]}",
                WhatsAppPhone = phone,
                Campaign = string.IsNullOrWhiteSpace(request.Campaign) ? "App" : request.Campaign.Trim(),
            };
            db.Invitados.Add(invitado);
            await db.SaveChangesAsync(ct);
        }

        var user = invitado.UserId is { } userId ? await users.FindByIdAsync(userId.ToString()) : null;
        // The sign-in is the phone, so its account follows the phone: when the office moved this number to another
        // invitado (or gave the old one de baja), the existing user is linked here instead of creating a second one.
        if (user is null && await users.FindByNameAsync($"inv{phone}") is { } byPhone)
        {
            user = byPhone;
            foreach (var previous in await db.Invitados.Where(i => i.UserId == byPhone.Id && i.Id != invitado.Id).ToListAsync(ct))
            {
                previous.UserId = null;
            }
            invitado.UserId = byPhone.Id;
        }
        if (user is not null && !user.Active)
        {
            throw new UnauthorizedException("Tu cuenta está bloqueada. Escríbenos por WhatsApp para ayudarte.");
        }
        if (user is null)
        {
            user = new User
            {
                UserName = $"inv{phone}",
                FullName = invitado.Name,
                PhoneNumber = phone,
                PhoneNumberConfirmed = true,
                MustChangePassword = false,
                CreatedAt = now,
            };
            IdentityErrors.ThrowIfFailed(await users.CreateAsync(user));
            IdentityErrors.ThrowIfFailed(await users.AddToRoleAsync(user, Roles.Invitado));
            invitado.UserId = user.Id;
        }
        // The code proves the phone: a blocked PIN opens again, and a forgotten one is removed so the app asks a new one.
        user.PinFailedCount = 0;
        if (request.ForgotPin)
        {
            user.PinHash = null;
        }
        user.LastAccess = now;
        await users.UpdateAsync(user);
        await db.SaveChangesAsync(ct);
        return new InvitadoSessionDto(await IssueSessionAsync(user, ct), isNew, NeedsPin: user.PinHash is null);
    }

    public async Task<SessionDto> PinLoginAsync(PinLoginRequest request, CancellationToken ct)
    {
        await pinLoginValidator.ValidateAndThrowAsync(request, ct);
        var phone = Phones.Normalize(request.Phone);
        var user = await users.FindByNameAsync($"inv{phone}");
        // Unknown phone or no PIN yet: the same answer as a wrong PIN, and no attempt is counted.
        if (user?.PinHash is null)
        {
            throw new UnauthorizedException(Pins.WrongPin);
        }
        if (!user.Active)
        {
            throw new UnauthorizedException("Tu cuenta está bloqueada. Escríbenos por WhatsApp para ayudarte.");
        }

        var maxAttempts = await settings.GetIntegerAsync(SettingKeys.PinAttempts, ct);
        if (Pins.IsBlocked(user.PinFailedCount, maxAttempts))
        {
            throw new UnauthorizedException(Pins.Blocked);
        }
        await EnsurePinMatchesAsync(user, request.Pin, maxAttempts);

        user.LastAccess = clock.UtcNow;
        await users.UpdateAsync(user);
        return await IssueSessionAsync(user, ct);
    }

    public async Task<PinStatusDto> GetPinStatusAsync(int userId, CancellationToken ct)
    {
        var user = await InvitadoUserAsync(userId);
        return new PinStatusDto(user.PinHash is not null);
    }

    public async Task<PinStatusDto> SavePinAsync(int userId, SavePinRequest request, CancellationToken ct)
    {
        await savePinValidator.ValidateAndThrowAsync(request, ct);
        var user = await InvitadoUserAsync(userId);
        // Changing it asks the current one, so a phone left unlocked is not enough; creating it (after the code) does not.
        if (user.PinHash is not null)
        {
            if (string.IsNullOrWhiteSpace(request.CurrentPin))
            {
                throw new DomainException("Escribe tu PIN actual.");
            }
            var maxAttempts = await settings.GetIntegerAsync(SettingKeys.PinAttempts, ct);
            if (Pins.IsBlocked(user.PinFailedCount, maxAttempts))
            {
                throw new DomainException(Pins.Blocked);
            }
            await EnsurePinMatchesAsync(user, request.CurrentPin, maxAttempts, asDomainError: true);
        }

        Pins.EnsureValid(request.NewPin);
        user.PinHash = users.PasswordHasher.HashPassword(user, request.NewPin.Trim());
        user.PinFailedCount = 0;
        await users.UpdateAsync(user);
        return new PinStatusDto(true);
    }

    public async Task CheckPinAsync(int userId, CheckPinRequest request, CancellationToken ct)
    {
        await checkPinValidator.ValidateAndThrowAsync(request, ct);
        var user = await InvitadoUserAsync(userId);
        if (user.PinHash is null)
        {
            throw new DomainException("Primero crea tu PIN.");
        }
        var maxAttempts = await settings.GetIntegerAsync(SettingKeys.PinAttempts, ct);
        if (Pins.IsBlocked(user.PinFailedCount, maxAttempts))
        {
            throw new DomainException(Pins.Blocked);
        }
        await EnsurePinMatchesAsync(user, request.Pin, maxAttempts, asDomainError: true);
        await users.UpdateAsync(user);
    }

    /// <summary>
    /// Checks the PIN against its hash. A wrong one counts the attempt (saved) and throws how many are left, or that it
    /// is now blocked; a right one clears the count. Signed in, the error is a 400 so the app keeps the session.
    /// </summary>
    private async Task EnsurePinMatchesAsync(User user, string pin, int maxAttempts, bool asDomainError = false)
    {
        var result = users.PasswordHasher.VerifyHashedPassword(user, user.PinHash!, pin.Trim());
        if (result == PasswordVerificationResult.Failed)
        {
            user.PinFailedCount++;
            await users.UpdateAsync(user);
            var message = Pins.FailureMessage(user.PinFailedCount, maxAttempts, asDomainError ? Pins.WrongPinSignedIn : Pins.WrongPin);
            throw asDomainError ? new DomainException(message) : new UnauthorizedException(message);
        }
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PinHash = users.PasswordHasher.HashPassword(user, pin.Trim());
        }
        user.PinFailedCount = 0;
    }

    private async Task<User> InvitadoUserAsync(int userId)
    {
        var user = await users.FindByIdAsync(userId.ToString()) ?? throw new UnauthorizedException(SessionExpired);
        if (!await users.IsInRoleAsync(user, Roles.Invitado))
        {
            throw new DomainException("El PIN es solo para la app del invitado.");
        }
        return user;
    }

    private async Task<SessionDto> IssueSessionAsync(User user, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var (role, roleName, permissions) = await RoleAndPermissionsAsync(user, ct);
        var (access, expiresAt) = tokens.CreateAccessToken(user, role, now);
        // The invitado app keeps its session open much longer (Acceso.SesionDias); every refresh counts it again.
        int? refreshDays = role == Roles.Invitado ? await settings.GetIntegerAsync(SettingKeys.InvitadoSessionDays, ct) : null;
        var (refresh, hash, refreshExpiresAt) = tokens.CreateRefreshToken(now, refreshDays);

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = hash,
            CreatedAt = now,
            ExpiresAt = refreshExpiresAt,
        });
        await db.SaveChangesAsync(ct);

        return new SessionDto(access, expiresAt, refresh, refreshExpiresAt, ToSessionUser(user, role, roleName, permissions));
    }

    private async Task<(string Role, string RoleName, IReadOnlyList<string> Permissions)> RoleAndPermissionsAsync(User user, CancellationToken ct)
    {
        var role = (await users.GetRolesAsync(user)).FirstOrDefault() ?? "";
        var roleName = await db.Roles.Where(r => r.Name == role).Select(r => r.DisplayName).FirstOrDefaultAsync(ct) ?? role;
        return (role, roleName, await permissionStore.GetAsync(role, ct));
    }

    private async Task RevokeAllAsync(int userId, CancellationToken ct)
    {
        var now = clock.UtcNow;
        await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);
    }

    private static SessionUserDto ToSessionUser(User u, string role, string roleName, IReadOnlyList<string> permissions) =>
        new(u.Id, u.FullName, u.UserName ?? "", role, roleName, u.MustChangePassword, permissions, ProfilePhoto.Version(u.PhotoPath));
}

/// <summary>
/// Identity errors in Spanish, since they reach the user.
/// </summary>
public class SpanishIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError PasswordMismatch() => new() { Code = nameof(PasswordMismatch), Description = "La contraseña actual no es correcta." };
    public override IdentityError PasswordTooShort(int length) => new() { Code = nameof(PasswordTooShort), Description = $"La contraseña debe tener al menos {length} caracteres." };
    public override IdentityError DuplicateUserName(string userName) => new() { Code = nameof(DuplicateUserName), Description = $"El usuario {userName} ya existe." };
    public override IdentityError DuplicateEmail(string email) => new() { Code = nameof(DuplicateEmail), Description = $"El correo {email} ya está registrado." };
    public override IdentityError InvalidUserName(string? userName) => new() { Code = nameof(InvalidUserName), Description = $"El usuario {userName} no es válido." };
    public override IdentityError InvalidEmail(string? email) => new() { Code = nameof(InvalidEmail), Description = $"El correo {email} no es válido." };
}

internal static class IdentityErrors
{
    public static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new DomainException(string.Join(" ", result.Errors.Select(e => e.Description)));
        }
    }
}
