using CleanCom.Domain.Common;

namespace CleanCom.Domain.Access;

/// <summary>
/// Rules of the invitado's PIN (docs/03-reglas-de-negocio.md, Acceso a la app del invitado): four digits that open the
/// app again without a code. The attempts come from Acceso.PinIntentos; out of attempts, the PIN is blocked until the
/// invitado signs in with a code and creates a new one.
/// </summary>
public static class Pins
{
    public const int Length = 4;

    /// <summary>Same message for an unknown phone, a phone without PIN and a wrong PIN, so nobody learns who is a client.</summary>
    public const string WrongPin = "Celular o PIN incorrectos.";

    /// <summary>Signed in (changing the PIN or turning on the fingerprint), the phone is known: only the PIN is wrong.</summary>
    public const string WrongPinSignedIn = "El PIN no es correcto.";

    public const string Blocked = "Tu PIN se bloqueó por varios intentos. Entra con un código para crear uno nuevo.";

    /// <summary>
    /// Throws, in Spanish, when the PIN is not four digits or is too easy to guess: all the same digit (1111) or a
    /// straight run up or down (1234, 9876).
    /// </summary>
    public static void EnsureValid(string? pin)
    {
        var value = pin?.Trim() ?? "";
        if (value.Length != Length || !value.All(char.IsAsciiDigit))
        {
            throw new DomainException($"El PIN debe tener {Length} números.");
        }
        if (value.Distinct().Count() == 1)
        {
            throw new DomainException("Elige un PIN que no repita el mismo número.");
        }
        var steps = value.Zip(value.Skip(1), (a, b) => b - a).Distinct().ToList();
        if (steps is [1] or [-1])
        {
            throw new DomainException("Elige un PIN que no sea una serie como 1234.");
        }
    }

    public static bool IsBlocked(int failedAttempts, int maxAttempts) => failedAttempts >= maxAttempts;

    /// <summary>
    /// The message after a wrong PIN, given the failed attempts counting this one: how many are left, or that the PIN
    /// is now blocked.
    /// </summary>
    public static string FailureMessage(int failedAttempts, int maxAttempts, string wrong = WrongPin)
    {
        if (IsBlocked(failedAttempts, maxAttempts))
        {
            return Blocked;
        }
        var left = maxAttempts - failedAttempts;
        return $"{wrong} Te queda{(left == 1 ? "" : "n")} {left} intento{(left == 1 ? "" : "s")}.";
    }
}
