namespace CleanCom.Application.Access;

/// <param name="Role">Role key, for example "Logistica".</param>
/// <param name="RoleName">Role name shown to the user, for example "Logística".</param>
/// <param name="Permissions">"screen:level" strings, for example "rutas:edit".</param>
/// <param name="PhotoVersion">Changes with each new profile photo (to reload it); null without photo.</param>
public record SessionUserDto(
    int Id,
    string FullName,
    string UserName,
    string Role,
    string RoleName,
    bool MustChangePassword,
    IReadOnlyList<string> Permissions,
    string? PhotoVersion);
