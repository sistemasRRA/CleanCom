using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using CleanCom.IntegrationTests.Infrastructure;

namespace CleanCom.IntegrationTests;

/// <summary>Mi perfil (docs/pantallas/oficina/usuarios.md#mi-perfil): each user changes only their own data and photo.</summary>
[Collection("api")]
public class ProfileTests(ApiFactory api)
{
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==";

    [Fact]
    public async Task A_user_changes_their_own_data_and_photo_but_not_their_role()
    {
        var admin = await api.AdminAsync();
        await admin.PostOkAsync("/usuarios", new
        {
            fullName = "Teresa Telemarketing Perfil",
            userName = "tele.perfil",
            email = (string?)null,
            phone = "5522225555",
            role = "Telemarketing",
            initialPassword = "Tele.Inicial2026",
            operadorId = (int?)null,
            createOperador = false,
            usualRutaId = (int?)null,
        });
        var tele = api.WithToken(await api.SignInOfficeAsync("tele.perfil", "Tele.Inicial2026", "Tele.Perfil2026"));

        var profile = await tele.GetOkAsync("/perfil");
        Assert.Equal("Telemarketing", profile.GetProperty("roleName").GetString());
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("photoVersion").ValueKind);

        // A role or user name in the body is ignored: those are changed in Usuarios.
        profile = await tele.PutOkAsync("/perfil", new { fullName = "  Teresa Pérez  ", email = "teresa@example.com", phone = "", role = "SuperUser", userName = "otra" });
        Assert.Equal("Teresa Pérez", profile.GetProperty("fullName").GetString());
        Assert.Equal("teresa@example.com", profile.GetProperty("email").GetString());
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("phone").ValueKind);
        Assert.Equal("tele.perfil", profile.GetProperty("userName").GetString());
        Assert.Equal("Telemarketing", profile.GetProperty("roleName").GetString());

        var invalid = await tele.PutAsync("/perfil", JsonContent(new { fullName = "", email = "no-es-correo", phone = (string?)null }));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await tele.GetAsync("/perfil/foto")).StatusCode);
        var notImage = await tele.PostAsync("/perfil/foto", Form(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9 }));
        Assert.Equal(HttpStatusCode.BadRequest, notImage.StatusCode);

        profile = await (await tele.PostAsync("/perfil/foto", Form(Convert.FromBase64String(Png)))).ReadOkAsync();
        var version = profile.GetProperty("photoVersion").GetString();
        Assert.False(string.IsNullOrEmpty(version));
        var photo = await tele.GetAsync("/perfil/foto");
        Assert.Equal(HttpStatusCode.OK, photo.StatusCode);
        Assert.Equal("image/png", photo.Content.Headers.ContentType?.MediaType);

        // The session (menu) gets the new name and the photo's version.
        var me = await tele.GetOkAsync("/auth/yo");
        Assert.Equal("Teresa Pérez", me.GetProperty("fullName").GetString());
        Assert.Equal(version, me.GetProperty("photoVersion").GetString());

        profile = await (await tele.DeleteAsync("/perfil/foto")).ReadOkAsync();
        Assert.Equal(JsonValueKind.Null, profile.GetProperty("photoVersion").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await tele.GetAsync("/perfil/foto")).StatusCode);
    }

    [Fact]
    public async Task The_office_puts_and_removes_the_photo_of_a_chofer()
    {
        var admin = await api.AdminAsync();
        var created = await admin.PostOkAsync("/usuarios", new
        {
            fullName = "Carlos Chofer Foto",
            userName = "chofer.foto",
            email = (string?)null,
            phone = (string?)null,
            role = "Chofer",
            initialPassword = "Chofer.Inicial2026",
            operadorId = (int?)null,
            createOperador = false,
            usualRutaId = (int?)null,
        });
        var id = created.GetProperty("id").GetInt32();
        Assert.Equal(JsonValueKind.Null, created.GetProperty("photoVersion").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/usuarios/{id}/foto")).StatusCode);

        var user = await (await admin.PostAsync($"/usuarios/{id}/foto", Form(Convert.FromBase64String(Png)))).ReadOkAsync();
        var version = user.GetProperty("photoVersion").GetString();
        Assert.False(string.IsNullOrEmpty(version));
        var photo = await admin.GetAsync($"/usuarios/{id}/foto");
        Assert.Equal(HttpStatusCode.OK, photo.StatusCode);
        Assert.Equal("image/png", photo.Content.Headers.ContentType?.MediaType);
        // The list shows the same version, and the chofer sees it as their own photo.
        var listed = (await admin.GetOkAsync("/usuarios")).EnumerateArray().Single(u => u.GetProperty("id").GetInt32() == id);
        Assert.Equal(version, listed.GetProperty("photoVersion").GetString());
        var chofer = api.WithToken(await api.SignInOfficeAsync("chofer.foto", "Chofer.Inicial2026", "Chofer.Foto2026"));
        Assert.Equal(HttpStatusCode.OK, (await chofer.GetAsync("/perfil/foto")).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync($"/usuarios/{id}/foto", Form([1, 2, 3, 4, 5, 6, 7, 8, 9]))).StatusCode);
        user = await (await admin.DeleteAsync($"/usuarios/{id}/foto")).ReadOkAsync();
        Assert.Equal(JsonValueKind.Null, user.GetProperty("photoVersion").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await admin.GetAsync($"/usuarios/{id}/foto")).StatusCode);
    }

    private static MultipartFormDataContent Form(byte[] bytes)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent { { file, "file", "foto.png" } };
    }

    private static StringContent JsonContent(object body) =>
        new(JsonSerializer.Serialize(body), System.Text.Encoding.UTF8, "application/json");
}
