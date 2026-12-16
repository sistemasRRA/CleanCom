using CleanCom.Domain.Access;
using CleanCom.Domain.Common;

namespace CleanCom.Tests.Access;

/// <summary>
/// PIN of the invitado app (docs/03-reglas-de-negocio.md, Acceso a la app del invitado): four digits, not all the same
/// nor a straight run, and blocked after Acceso.PinIntentos (5) wrong ones.
/// </summary>
public class PinTests
{
    [Theory]
    [InlineData("2580")]
    [InlineData("1357")]
    [InlineData("0912")]
    [InlineData(" 4821 ")]
    public void A_pin_of_four_digits_that_is_not_obvious_is_valid(string pin) => Pins.EnsureValid(pin);

    [Theory]
    [InlineData("", "4 números")]
    [InlineData("123", "4 números")]
    [InlineData("12345", "4 números")]
    [InlineData("12a4", "4 números")]
    [InlineData("1111", "no repita")]
    [InlineData("0000", "no repita")]
    [InlineData("1234", "serie")]
    [InlineData("6789", "serie")]
    [InlineData("9876", "serie")]
    [InlineData("3210", "serie")]
    public void A_short_or_obvious_pin_is_rejected(string pin, string message) =>
        Assert.Contains(message, Assert.Throws<DomainException>(() => Pins.EnsureValid(pin)).Message);

    [Fact]
    public void Each_wrong_pin_says_how_many_attempts_are_left_and_the_fifth_blocks_it()
    {
        Assert.Equal("Celular o PIN incorrectos. Te quedan 4 intentos.", Pins.FailureMessage(1, 5));
        Assert.Equal("Celular o PIN incorrectos. Te queda 1 intento.", Pins.FailureMessage(4, 5));
        Assert.False(Pins.IsBlocked(4, 5));

        Assert.Equal(Pins.Blocked, Pins.FailureMessage(5, 5));
        Assert.True(Pins.IsBlocked(5, 5));
    }
}
