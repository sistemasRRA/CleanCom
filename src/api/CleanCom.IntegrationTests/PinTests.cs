using System.Net;
using System.Text.Json;
using CleanCom.IntegrationTests.Infrastructure;

namespace CleanCom.IntegrationTests;

/// <summary>
/// PIN of the invitado app (docs/03-reglas-de-negocio.md, Acceso a la app del invitado): the code registers, the PIN
/// signs in again, five wrong ones block it and "¿Olvidaste tu PIN?" with a new code lets the invitado create another.
/// </summary>
[Collection("api")]
public class PinTests(ApiFactory api)
{
    /// <summary>An anonymous client with its own IP, so the 10-a-minute limit per IP of the sign-in is not shared.</summary>
    private HttpClient From(string ip)
    {
        var client = api.Anonymous();
        client.DefaultRequestHeaders.Add(ApiFactory.ClientIpHeader, ip);
        return client;
    }

    private async Task<JsonElement> CodeAsync(HttpClient client, string phone, bool forgotPin = false)
    {
        await client.PostOkAsync("/auth/codigo", new { phone });
        return await client.PostOkAsync("/auth/verificar", new { phone, code = api.AccessCodes.CodeFor(phone), forgotPin });
    }

    [Fact]
    public async Task The_code_registers_then_the_invitado_creates_a_pin_and_signs_in_with_it()
    {
        const string phone = "5530000401";
        var client = From("10.40.1.1");

        var verified = await CodeAsync(client, phone);
        Assert.True(verified.GetProperty("needsPin").GetBoolean());
        var invitado = api.WithToken(verified.GetProperty("session").GetProperty("accessToken").GetString()!);

        var obvious = await invitado.PutJsonAsync("/auth/pin", new { newPin = "1234" });
        Assert.Contains("1234", (await obvious.ReadProblemAsync(HttpStatusCode.BadRequest)).GetProperty("detail").GetString());
        await invitado.PutOkAsync("/auth/pin", new { newPin = "2580" });
        Assert.True((await invitado.GetOkAsync("/auth/pin")).GetProperty("hasPin").GetBoolean());

        // Changing it asks the current one.
        var withoutCurrent = await invitado.PutJsonAsync("/auth/pin", new { newPin = "1357" });
        await withoutCurrent.ReadProblemAsync(HttpStatusCode.BadRequest);

        var session = await client.PostOkAsync("/auth/pin", new { phone = "55 3000 0401", pin = "2580" });
        Assert.Equal("Invitado", session.GetProperty("user").GetProperty("role").GetString());
        // The invitado's session lasts Acceso.SesionDias (90), not the office's 14 days.
        var lasts = session.GetProperty("refreshExpiresAt").GetDateTimeOffset() - DateTimeOffset.UtcNow;
        Assert.InRange(lasts.TotalDays, 89, 91);

        // Signed in again by code, there is a PIN already: the app does not ask for one.
        // A new code only after Acceso.CodigoReenvioSegundos.
        api.Clock.Advance(TimeSpan.FromMinutes(2));
        try
        {
            Assert.False((await CodeAsync(From("10.40.1.2"), phone)).GetProperty("needsPin").GetBoolean());
        }
        finally
        {
            api.Clock.Reset();
        }
    }

    [Fact]
    public async Task Five_wrong_pins_block_it_until_a_new_code_and_a_new_pin()
    {
        const string phone = "5530000402";
        var client = From("10.40.2.1");
        var invitado = api.WithToken((await CodeAsync(client, phone)).GetProperty("session").GetProperty("accessToken").GetString()!);
        await invitado.PutOkAsync("/auth/pin", new { newPin = "2580" });

        var first = await client.PostJsonAsync("/auth/pin", new { phone, pin = "9999" });
        Assert.Equal("Celular o PIN incorrectos. Te quedan 4 intentos.", (await first.ReadProblemAsync(HttpStatusCode.Unauthorized)).GetProperty("detail").GetString());
        for (var i = 0; i < 3; i++)
        {
            await (await client.PostJsonAsync("/auth/pin", new { phone, pin = "9999" })).ReadProblemAsync(HttpStatusCode.Unauthorized);
        }
        var fifth = await client.PostJsonAsync("/auth/pin", new { phone, pin = "9999" });
        Assert.Contains("se bloqueó", (await fifth.ReadProblemAsync(HttpStatusCode.Unauthorized)).GetProperty("detail").GetString());

        // Blocked, not even the right one opens.
        var right = await client.PostJsonAsync("/auth/pin", new { phone, pin = "2580" });
        Assert.Contains("se bloqueó", (await right.ReadProblemAsync(HttpStatusCode.Unauthorized)).GetProperty("detail").GetString());

        // An unknown phone gets the same answer as a wrong PIN: nobody learns who is a client.
        var unknown = await From("10.40.2.2").PostJsonAsync("/auth/pin", new { phone = "5530009999", pin = "2580" });
        Assert.Equal("Celular o PIN incorrectos.", (await unknown.ReadProblemAsync(HttpStatusCode.Unauthorized)).GetProperty("detail").GetString());

        // "¿Olvidaste tu PIN?": a new code removes the old PIN and the app asks a new one, with no current PIN.
        var other = From("10.40.2.3");
        api.Clock.Advance(TimeSpan.FromMinutes(2));
        try
        {
            var verified = await CodeAsync(other, phone, forgotPin: true);
            Assert.True(verified.GetProperty("needsPin").GetBoolean());
            var signedIn = api.WithToken(verified.GetProperty("session").GetProperty("accessToken").GetString()!);
            await signedIn.PutOkAsync("/auth/pin", new { newPin = "4821" });
        }
        finally
        {
            api.Clock.Reset();
        }

        var old = await other.PostJsonAsync("/auth/pin", new { phone, pin = "2580" });
        await old.ReadProblemAsync(HttpStatusCode.Unauthorized);
        await other.PostOkAsync("/auth/pin", new { phone, pin = "4821" });
    }
}
