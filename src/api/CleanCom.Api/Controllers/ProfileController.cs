using CleanCom.Api.Common;
using CleanCom.Application.Access;
using CleanCom.Application.Common;
using CleanCom.Domain.Common;
using Microsoft.AspNetCore.Mvc;

namespace CleanCom.Api.Controllers;

/// <summary>Mi perfil: the signed-in user's own data and photo. Each endpoint only reaches the user of the session.</summary>
[ApiController]
[Route("perfil")]
[Tags("Mi perfil")]
public class ProfileController(IUserService users) : ControllerBase
{
    [HttpGet]
    public Task<ProfileDto> Get(CancellationToken ct) => users.GetProfileAsync(UserId(), ct);

    /// <summary>Name, email and phone. The role and the user name are changed in Usuarios.</summary>
    [HttpPut]
    public Task<ProfileDto> Update(UpdateProfileRequest request, CancellationToken ct) => users.UpdateProfileAsync(UserId(), request, ct);

    /// <summary>Multipart with the photo in "file" (JPG, PNG or WebP); replaces the previous one.</summary>
    [HttpPost("foto")]
    [RequestSizeLimit(ProfilePhoto.MaxBytes + 64 * 1024)]
    public async Task<ProfileDto> SetPhoto([FromForm] ProfilePhotoUpload form, CancellationToken ct)
    {
        if (form.File is null)
        {
            throw new DomainException("Falta la foto.");
        }
        await using var content = form.File.OpenReadStream();
        return await users.SetPhotoAsync(UserId(), content, form.File.Length, ct);
    }

    [HttpDelete("foto")]
    public Task<ProfileDto> RemovePhoto(CancellationToken ct) => users.RemovePhotoAsync(UserId(), ct);

    /// <summary>The photo (the version in the query only changes the URL, so the browser reloads a new one).</summary>
    [HttpGet("foto")]
    public async Task<IActionResult> Photo(CancellationToken ct) =>
        await users.OpenPhotoAsync(UserId(), ct) is { } photo
            ? File(photo.Content, photo.ContentType)
            : NotFound();

    private int UserId() => User.GetUserId() ?? throw new UnauthorizedException("La sesión no es válida.");
}

/// <summary>Multipart form of the profile photo.</summary>
public class ProfilePhotoUpload
{
    public IFormFile? File { get; set; }
}
