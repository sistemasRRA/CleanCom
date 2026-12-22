namespace CleanCom.Application.Access;

/// <param name="PhotoVersion">Changes with each new photo (GET /usuarios/{id}/foto?v=…); null without photo.</param>
/// <param name="CredentialsEmail">Only in the answer of POST /usuarios: whether the user and password went out by email.</param>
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
    string? PhotoVersion = null,
    CredentialsEmailDto? CredentialsEmail = null);

/// <summary>
/// The email with the user name and the temporary password, sent when a user is created or the office assigns a
/// temporary password.
/// </summary>
/// <param name="Sent">It went out to the user's email.</param>
/// <param name="Message">What the office reads, in Spanish ("Le enviamos su usuario y contraseña a …").</param>
public record CredentialsEmailDto(bool Sent, string Message);
