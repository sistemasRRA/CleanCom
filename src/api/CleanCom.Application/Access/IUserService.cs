namespace CleanCom.Application.Access;

public interface IUserService
{
    Task<IReadOnlyList<UserDto>> ListAsync(string? role, CancellationToken ct);
    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken ct);
    Task<UserDto> UpdateAsync(int id, UpdateUserRequest request, CancellationToken ct);
    Task<CredentialsEmailDto> ResetPasswordAsync(int id, ResetPasswordRequest request, CancellationToken ct);

    /// <summary>Roles the current user can assign: never Invitado, and SuperUser only to another SuperUser.</summary>
    Task<IReadOnlyList<RoleOptionDto>> ListAssignableRolesAsync(CancellationToken ct);

    /// <summary>Full names by user id, to show who did something (histories).</summary>
    Task<IReadOnlyDictionary<int, string>> NamesAsync(IReadOnlyCollection<int> ids, CancellationToken ct);

    // ---- Mi perfil: always the signed-in user. ----
    Task<ProfileDto> GetProfileAsync(int userId, CancellationToken ct);
    Task<ProfileDto> UpdateProfileAsync(int userId, UpdateProfileRequest request, CancellationToken ct);

    /// <summary>JPG, PNG or WebP of up to <see cref="ProfilePhoto.MaxBytes"/>; replaces the previous one.</summary>
    Task<ProfileDto> SetPhotoAsync(int userId, Stream photo, long length, CancellationToken ct);

    /// <summary>Takes the photo off the profile; the file stays on disk, like every other record.</summary>
    Task<ProfileDto> RemovePhotoAsync(int userId, CancellationToken ct);

    /// <summary>Usuarios: the office puts or changes another user's photo (for example the chofer's, which the invitado sees).</summary>
    Task<UserDto> SetUserPhotoAsync(int id, Stream photo, long length, CancellationToken ct);

    /// <summary>Usuarios: takes the photo off another user; the file stays on disk.</summary>
    Task<UserDto> RemoveUserPhotoAsync(int id, CancellationToken ct);

    /// <summary>The photo file and its content type; null without photo.</summary>
    Task<(Stream Content, string ContentType)?> OpenPhotoAsync(int userId, CancellationToken ct);
}
