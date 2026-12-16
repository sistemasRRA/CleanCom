namespace CleanCom.Application.Access;

/// <param name="Phone">The invitado's cell phone; 10 digits (with or without +52).</param>
public record SendCodeRequest(string Phone);

/// <param name="SentTo">The number, half hidden ("55 **** 5678").</param>
/// <param name="ResendInSeconds">When a new code can be asked for.</param>
public record CodeSentDto(string SentTo, int ExpiresInMinutes, int ResendInSeconds);

/// <param name="Campaign">Source or campaign of the link the invitado came from ("Invitar a la app"), if any.</param>
/// <param name="ForgotPin">"¿Olvidaste tu PIN?": the code proves the phone, so the old PIN is removed and the app asks a new one.</param>
public record VerifyCodeRequest(string Phone, string Code, string? Campaign = null, bool ForgotPin = false);

/// <summary>The invitado's session after the code.</summary>
/// <param name="NewInvitado">The phone was not in the CRM: the app asks the name and "¿cómo nos conociste?" once.</param>
/// <param name="NeedsPin">The invitado has no PIN yet (new, from before the PIN, or it was forgotten): the app asks to create one.</param>
public record InvitadoSessionDto(SessionDto Session, bool NewInvitado, bool NeedsPin = false);

/// <summary>Invitado app: sign in again with the phone and the PIN, without a code.</summary>
public record PinLoginRequest(string Phone, string Pin);

/// <param name="NewPin">Four digits; not all the same nor a run like 1234.</param>
/// <param name="CurrentPin">Required when the invitado already has a PIN (changing it from Mi cuenta).</param>
public record SavePinRequest(string NewPin, string? CurrentPin = null);

public record CheckPinRequest(string Pin);

/// <param name="HasPin">The invitado created a PIN: Mi cuenta offers to change it; without one, to create it.</param>
public record PinStatusDto(bool HasPin);
