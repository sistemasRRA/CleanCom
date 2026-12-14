namespace CleanCom.Application.Access;

/// <param name="PhotoVersion">Changes with each new photo (GET /usuarios/{id}/foto?v=…); null without photo.</param>
public record UserDto(
    int Id,
    string FullName,
    string UserName,
    string? Email,
    string? Phone,
    string Role,
    string RoleName,
    bool Active,
    bool MustChangePassword,
    DateTimeOffset? LastAccess,
    int? OperadorId,
    string? OperadorName,
    string? PhotoVersion = null);
