using CleanCom.Api.Common;
using CleanCom.Application.Legal;
using CleanCom.Domain.Access;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CleanCom.Api.Controllers;

/// <summary>Aviso de privacidad and términos y condiciones: versions published by the office, read by anyone.</summary>
[ApiController]
[Route("legal")]
[Tags("Documentos legales")]
public class LegalController(LegalService service) : ControllerBase
{
    /// <summary>
    /// The current version of aviso-de-privacidad or terminos-y-condiciones. Public (no session): the web pages the
    /// app stores link to and the invitado app before signing in read it.
    /// </summary>
    [HttpGet("{slug}")]
    [AllowAnonymous]
    public Task<LegalDocumentDto> Current(string slug, CancellationToken ct) => service.GetCurrentAsync(slug, ct);

    /// <summary>Every version of both documents, newest first.</summary>
    [HttpGet]
    [RequireScreen(Screens.Operacion, AccessLevel.View)]
    public Task<IReadOnlyList<LegalDocumentDto>> List(CancellationToken ct) => service.ListAsync(ct);

    /// <summary>Publishes a new version; with askAgain the invitados accept it again when they open the app.</summary>
    [HttpPost]
    [RequireScreen(Screens.Operacion, AccessLevel.Edit)]
    public Task<LegalDocumentDto> Publish(PublishLegalDocumentRequest request, CancellationToken ct) => service.PublishAsync(request, ct);
}
