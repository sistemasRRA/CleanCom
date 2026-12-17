namespace CleanCom.Application.Access;

/// <summary>"¿Olvidaste tu contraseña?" of the office: the user name or the email of the user.</summary>
public record ForgotPasswordRequest(string UserName);

/// <param name="Token">The token of the link that arrived by email.</param>
public record ResetForgottenPasswordRequest(string Token, string NewPassword);
