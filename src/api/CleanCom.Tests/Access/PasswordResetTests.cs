using CleanCom.Domain.Access;
using CleanCom.Domain.Common;

namespace CleanCom.Tests.Access;

/// <summary>
/// "¿Olvidaste tu contraseña?" of the office (docs/03-reglas-de-negocio.md, Restablecer contraseña de oficina): the
/// link is valid 60 minutes (Acceso.RestablecerMinutos), works once, and up to 3 go out per user and hour
/// (Acceso.RestablecerPorHora).
/// </summary>
public class PasswordResetTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 17, 18, 0, 0, TimeSpan.Zero);

    private static PasswordReset Reset(string token, DateTimeOffset? expires = null) =>
        new() { UserId = 7, TokenHash = PasswordResets.Hash(token), ExpiresAt = expires ?? Now.AddMinutes(60), CreatedAt = Now };

    [Fact]
    public void A_token_is_long_random_and_safe_in_a_link_and_only_its_hash_is_kept()
    {
        var token = PasswordResets.GenerateToken();
        Assert.Matches("^[A-Za-z0-9_-]{43}$", token);
        Assert.NotEqual(token, PasswordResets.GenerateToken());
        Assert.DoesNotContain(token, Reset(token).TokenHash);
        Assert.Equal(PasswordResets.Hash(token), PasswordResets.Hash($" {token} "));
    }

    [Fact]
    public void An_open_link_works_until_it_expires()
    {
        PasswordResets.EnsureUsable(Reset("a", Now.AddMinutes(60)), Now.AddMinutes(59));
        // Asked at 12:00 with 60 minutes: at 13:00 it no longer works.
        var expired = Assert.Throws<DomainException>(() => PasswordResets.EnsureUsable(Reset("a", Now.AddMinutes(60)), Now.AddMinutes(60)));
        Assert.Equal(PasswordResets.NotValid, expired.Message);
    }

    [Fact]
    public void A_used_replaced_or_unknown_link_does_not_work()
    {
        var used = Reset("a");
        used.ClosedAt = Now;
        Assert.Throws<DomainException>(() => PasswordResets.EnsureUsable(used, Now));
        Assert.Throws<DomainException>(() => PasswordResets.EnsureUsable(null, Now));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    public void Up_to_three_links_an_hour(int sentInLastHour, bool canSend) =>
        Assert.Equal(canSend, PasswordResets.CanSend(sentInLastHour, perHour: 3));
}
