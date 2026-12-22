using CleanCom.Api.Common;
using CleanCom.Application.Access;
using CleanCom.Domain.Access;
using Microsoft.AspNetCore.Mvc;

namespace CleanCom.Api.Controllers;

[ApiController]
[Route("usuarios")]
[Tags("Usuarios")]
public class UsersController(IUserService service) : ControllerBase
{
    [HttpGet]
    [RequireScreen(Screens.Usuarios, AccessLevel.View)]
    public Task<IReadOnlyList<UserDto>> List([FromQuery] string? role, CancellationToken ct) =>
        service.ListAsync(role, ct);

    [HttpPost]
    [RequireScreen(Screens.Usuarios, AccessLevel.Edit)]
    [ProducesResponseType<UserDto>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(CreateUserRequest request, CancellationToken ct)
    {
        var user = await service.CreateAsync(request, ct);
        return Created($"/usuarios/{user.Id}", user);
    }

    [HttpPut("{id:int}")]
    [RequireScreen(Screens.Usuarios, AccessLevel.Edit)]
    public Task<UserDto> Update(int id, UpdateUserRequest request, CancellationToken ct) =>
        service.UpdateAsync(id, request, ct);

    /// <summary>Roles for the user form: never Invitado; SuperUser only when the caller is SuperUser.</summary>
    [HttpGet("roles")]
    [RequireScreen(Screens.Usuarios, AccessLevel.View)]
    public Task<IReadOnlyList<RoleOptionDto>> AssignableRoles(CancellationToken ct) =>
        service.ListAssignableRolesAsync(ct);

    /// <summary>
    /// The photo of a user, for example a chofer's (the invitado sees it while the chofer goes to them). Multipart with the
    /// photo in "file" (JPG, PNG or WebP); replaces the previous one.
    /// </summary>
    [HttpPost("{id:int}/foto")]
    [RequireScreen(Screens.Usuarios, AccessLevel.Edit)]
    [RequestSizeLimit(ProfilePhoto.MaxBytes + 64 * 1024)]
    public async Task<UserDto> SetPhoto(int id, [FromForm] ProfilePhotoUpload form, CancellationToken ct)
    {
        if (form.File is null)
        {
            throw new CleanCom.Domain.Common.DomainException("Falta la foto.");
        }
        await using var content = form.File.OpenReadStream();
        return await service.SetUserPhotoAsync(id, content, form.File.Length, ct);
    }

    [HttpDelete("{id:int}/foto")]
    [RequireScreen(Screens.Usuarios, AccessLevel.Edit)]
    public Task<UserDto> RemovePhoto(int id, CancellationToken ct) => service.RemoveUserPhotoAsync(id, ct);

    /// <summary>The photo of a user (the version in the query only changes the URL).</summary>
    [HttpGet("{id:int}/foto")]
    [RequireScreen(Screens.Usuarios, AccessLevel.View)]
    [ProducesResponseType(typeof(FileStreamResult), StatusCodes.Status200OK)]
    public async Task<IActionResult> Photo(int id, CancellationToken ct) =>
        await service.OpenPhotoAsync(id, ct) is { } photo ? File(photo.Content, photo.ContentType) : NotFound();

    /// <summary>
    /// Assigns a temporary password; the user must change it on the next sign-in. It is emailed to the user when they
    /// have an email; the answer says whether it went out.
    /// </summary>
    [HttpPost("{id:int}/restablecer")]
    [RequireScreen(Screens.Usuarios, AccessLevel.Edit)]
    public async Task<ActionResult<CredentialsEmailDto>> ResetPassword(int id, ResetPasswordRequest request, CancellationToken ct) =>
        await service.ResetPasswordAsync(id, request, ct);
}
