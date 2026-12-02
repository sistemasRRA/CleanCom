namespace CleanCom.Application.Access;

/// <summary>The signed-in user's own data (Mi perfil). The role and the user name are changed only in Usuarios.</summary>
/// <param name="PhotoVersion">Changes with each new photo (to reload it); null without photo.</param>
public record ProfileDto(
    int Id,
    string FullName,
    string UserName,
    string? Email,
    string? Phone,
    string RoleName,
    string? PhotoVersion);

public record UpdateProfileRequest(string FullName, string? Email, string? Phone);

public static class ProfilePhoto
{
    /// <summary>The web crops and shrinks it before uploading; this is only the ceiling.</summary>
    public const long MaxBytes = 5 * 1024 * 1024;

    /// <summary>The saved file name is new on every upload, so it serves as the version.</summary>
    public static string? Version(string? path) => path is null ? null : Path.GetFileNameWithoutExtension(path);
}
