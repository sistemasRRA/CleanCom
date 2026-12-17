using System.Security.Cryptography;
using System.Text;
using CleanCom.Domain.Common;

namespace CleanCom.Domain.Access;

/// <summary>
/// A link to reset an office password, sent by email ("¿Olvidaste tu contraseña?"). Only the hash of its token is
/// stored. It is used once; asking for a new one leaves the earlier ones unusable.
/// </summary>
public class PasswordReset : Entity
{
    public int UserId { get; set; }
    public string TokenHash { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
    /// <summary>When it was used or replaced by a newer link; null while it can still be used.</summary>
    public DateTimeOffset? ClosedAt { get; set; }
}

/// <summary>Rules of the reset links; the time and the limit come from Acceso.Restablecer* settings.</summary>
public static class PasswordResets
{
    public const string NotValid = "La liga para restablecer tu contraseña ya no sirve: ya se usó, venció o pediste una más nueva. Pide otra.";

    /// <summary>32 random bytes in URL-safe Base64 (43 characters), from a cryptographic generator.</summary>
    public static string GenerateToken() =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token.Trim())));

    /// <summary>
    /// Whether another link can be sent: fewer than Acceso.RestablecerPorHora in the last hour. When not, nothing is
    /// sent and the answer is the same, so nobody learns which users exist.
    /// </summary>
    public static bool CanSend(int sentInLastHour, int perHour) => sentInLastHour < perHour;

    /// <summary>Throws, in Spanish, when the link does not exist, was used or replaced, or expired.</summary>
    public static void EnsureUsable(PasswordReset? reset, DateTimeOffset now)
    {
        if (reset is null || reset.ClosedAt is not null || reset.ExpiresAt <= now)
        {
            throw new DomainException(NotValid);
        }
    }
}
