using CleanCom.Domain.Common;
using CleanCom.Domain.Access;
using CleanCom.Domain.Avisos;
using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Crm;
using CleanCom.Domain.Fleet;
using CleanCom.Domain.Kpis;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Pedidos;
using CleanCom.Domain.People;
using CleanCom.Domain.Promociones;
using CleanCom.Domain.Routing;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Common;

/// <summary>
/// Data access used by the use cases. Implemented by the Infrastructure DbContext.
/// </summary>
public interface ICleanComDbContext
{
    DbSet<Setting> Settings { get; }
    DbSet<Ruta> Rutas { get; }
    DbSet<Zona> Zonas { get; }
    DbSet<ZonaVisitDay> ZonaVisitDays { get; }
    DbSet<PostalCodeCoverage> Coverage { get; }
    DbSet<PostalCode> PostalCodes { get; }
    DbSet<Lugar> Lugares { get; }
    DbSet<ParadaType> ParadaTypes { get; }
    DbSet<LineaServicio> LineasServicio { get; }
    DbSet<CleanCom.Domain.Precios.Precio> Precios { get; }
    DbSet<CleanCom.Domain.Precios.PedidoPrenda> PedidoPrendas { get; }
    DbSet<NonWorkingDay> NonWorkingDays { get; }
    DbSet<Reason> Reasons { get; }
    DbSet<Operador> Operadores { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<Invitado> Invitados { get; }
    DbSet<Address> Addresses { get; }
    DbSet<Pedido> Pedidos { get; }
    DbSet<RutaDia> RutaDias { get; }
    DbSet<Parada> Paradas { get; }
    DbSet<Contact> Contacts { get; }
    DbSet<CrmSnapshot> CrmSnapshots { get; }
    DbSet<ChangeLog> ChangeLogs { get; }
    DbSet<ParadaFija> ParadasFijas { get; }
    DbSet<ParadaFijaException> ParadaFijaExceptions { get; }
    DbSet<Viaje> Viajes { get; }
    DbSet<PedidoEvento> PedidoEventos { get; }
    DbSet<Ticket> Tickets { get; }
    DbSet<Evidence> Evidence { get; }
    DbSet<ReferencePayment> ReferencePayments { get; }
    DbSet<CleanCom.Domain.Catalogs.FormaPago> FormasPago { get; }
    DbSet<CorteCaja> CortesCaja { get; }
    DbSet<ChoferLocation> ChoferLocations { get; }
    DbSet<Unidad> Unidades { get; }
    DbSet<UnidadDocument> UnidadDocuments { get; }
    DbSet<UnidadEvent> UnidadEvents { get; }
    DbSet<RecurringPayment> RecurringPayments { get; }
    DbSet<FleetAlertRule> FleetAlertRules { get; }
    DbSet<FleetEmailNotice> FleetEmailNotices { get; }
    DbSet<FleetSummaryEmail> FleetSummaryEmails { get; }
    DbSet<KpiRedAlert> KpiRedAlerts { get; }
    DbSet<Promocion> Promociones { get; }
    DbSet<Beneficio> Beneficios { get; }
    DbSet<Plantilla> Plantillas { get; }
    DbSet<Aviso> Avisos { get; }
    DbSet<DispositivoPush> DispositivosPush { get; }
    DbSet<AvisoOficina> AvisosOficina { get; }
    DbSet<KpiGoal> KpiGoals { get; }
    DbSet<KpiValue> KpiValues { get; }
    DbSet<TravelLeg> TravelLegs { get; }
    DbSet<ChecklistItem> ChecklistItems { get; }
    DbSet<ShiftChecklistAnswer> ShiftChecklistAnswers { get; }
    DbSet<ShiftChecklistAlert> ShiftChecklistAlerts { get; }
    DbSet<SucursalHandoff> SucursalHandoffs { get; }
    DbSet<SucursalHandoffPhoto> SucursalHandoffPhotos { get; }
    DbSet<CleanCom.Domain.Legal.LegalDocument> LegalDocuments { get; }
    DbSet<CleanCom.Domain.Legal.LegalAcceptance> LegalAcceptances { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>To forget what a failed step left half done before the next one (a job going through several rutas).</summary>
    Microsoft.EntityFrameworkCore.ChangeTracking.ChangeTracker ChangeTracker { get; }
}

/// <summary>
/// Pushes what changes during the day to the office in real time (SignalR hub "operacion"). A failure to push never
/// fails the request: the screens also reload on their own.
/// </summary>
public interface IOperacionNotifier
{
    /// <summary>Where a chofer is now (live map).</summary>
    Task LocationAsync(LiveLocationDto location, CancellationToken ct);

    /// <summary>A parada changed state (en camino, llegué, cerrada, no realizada).</summary>
    Task ParadaAsync(ParadaChangedDto change, CancellationToken ct);

    /// <summary>
    /// Saved changes to the plan of some rutas del día (paradas added, moved, optimized or removed, chofer or unidad),
    /// whoever made them: the office reloads those days.
    /// </summary>
    Task RutasAsync(RutasChangedDto change, CancellationToken ct);
}

/// <summary>Rutas del día whose plan changed, and their days.</summary>
public record RutasChangedDto(IReadOnlyList<DateOnly> Dates, IReadOnlyList<int> RutaDiaIds);

/// <summary>The chofer's last known position on a RutaDia.</summary>
/// <param name="Live">Received in this run of the API; false when it comes from the saved history after a restart.</param>
/// <param name="SignalLostAt">
/// When this position stops counting as current if no newer one arrives (<see cref="At"/> + Gps.SinSenalMinutos); the
/// map shows it as old from then on.
/// </param>
public record LiveLocationDto(
    int RutaDiaId,
    DateOnly Date,
    int RutaId,
    string RutaCode,
    string? RutaColor,
    string? OperadorName,
    double Lat,
    double Lng,
    DateTimeOffset At,
    int? AccuracyMeters,
    bool Live = true,
    DateTimeOffset? SignalLostAt = null);

/// <summary>A parada that changed state; the office reloads that ruta.</summary>
public record ParadaChangedDto(int RutaDiaId, DateOnly Date, int ParadaId, CleanCom.Domain.Routing.ParadaState State);

/// <summary>
/// User making the request (null in background jobs or anonymous requests).
/// </summary>
/// <summary>The invitado's user in the app: whether it can sign in and when it last did.</summary>
public record AppUserInfo(bool Active, DateTimeOffset? LastAccess);

/// <summary>The invitados' app accounts (users with the Invitado role), for the CRM.</summary>
public interface IInvitadoAccounts
{
    Task<IReadOnlyDictionary<int, AppUserInfo>> InfoAsync(IReadOnlyCollection<int> userIds, CancellationToken ct);

    /// <summary>Users whose access is blocked (few), so the CRM filters the account state in SQL.</summary>
    Task<IReadOnlyList<int>> BlockedUserIdsAsync(CancellationToken ct);

    /// <summary>Blocks or unblocks the access; blocking also ends the open sessions.</summary>
    Task SetActiveAsync(int userId, bool active, CancellationToken ct);

    /// <summary>
    /// "Eliminar mi cuenta": the user loses its name, phone, email, PIN and photo, cannot sign in again and its sessions
    /// end. The sign-in codes sent to <paramref name="phones"/> lose the phone.
    /// </summary>
    Task AnonymizeAsync(int userId, IReadOnlyCollection<string> phones, CancellationToken ct);
}

/// <summary>
/// Photos and documents on the server's disk (Archivos:Ruta), never in SQL Server. Paths are relative to that folder.
/// </summary>
public interface IFileStore
{
    /// <summary>Saves the content under <paramref name="folder"/> with a new name and returns its relative path.</summary>
    Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken ct);

    /// <summary>Opens a saved file; null when it is not there.</summary>
    Stream? OpenRead(string relativePath);
}

/// <summary>
/// Inserts many new rows in one go (SqlBulkCopy), for imports of catalogs like the postal codes. Audit fields are
/// set by the caller; nothing else goes through the change tracker.
/// </summary>
public interface IBulkInserter
{
    Task InsertAsync<T>(IReadOnlyCollection<T> rows, CancellationToken ct) where T : class;
}

public interface ICurrentUser
{
    int? Id { get; }
}

/// <summary>404: what was requested does not exist.</summary>
public class NotFoundException(string message) : Exception(message);

/// <summary>409: clashes with something that already exists.</summary>
public class ConflictException(string message) : Exception(message);

/// <summary>409: the action needs the user to confirm it (the request is repeated with the confirmation).</summary>
public class ConfirmationRequiredException(string message) : Exception(message);

/// <summary>401: invalid credentials or token.</summary>
public class UnauthorizedException(string message) : Exception(message);

/// <summary>
/// Sends the invitado app's sign-in code (WhatsApp, SMS as backup). Today by SMS through Twilio once it is configured;
/// the development build also writes it to the log.
/// </summary>
public interface IAccessCodeSender
{
    Task SendAsync(string phone, string code, int minutes, CancellationToken ct);
}

/// <summary>
/// Who gets an email when a rule says "correos o roles" (Reglas de aviso de flota): an address stays as it is; a role
/// (its key, "Administracion", or its name, "Administración") gives the emails of its active users that have one.
/// </summary>
public interface IRecipientDirectory
{
    Task<IReadOnlyList<string>> EmailsAsync(IReadOnlyCollection<string> recipients, CancellationToken ct);

    /// <summary>Name and email of the active users among <paramref name="userIds"/>; one without email comes with null.</summary>
    Task<IReadOnlyDictionary<int, (string Name, string? Email)>> UsersAsync(IReadOnlyCollection<int> userIds, CancellationToken ct);
}

/// <summary>Links to the office web for the emails (Web__Url); null while it is not configured.</summary>
public interface IOfficeWeb
{
    string? Link(string path);
}

/// <summary>
/// An email of the system (docs/04-integraciones.md, Correo), to one or more addresses. The body is plain text; the mail
/// server also sends it as HTML with the CleanCom design (logo, banner and contacts at the bottom).
/// </summary>
/// <param name="Action">A button in the HTML version, for a link that is also in the text.</param>
public record EmailMessage(IReadOnlyList<string> To, string Subject, string Body, EmailAction? Action = null);

/// <summary>The main link of an email, shown as a button ("Crear contraseña nueva").</summary>
public record EmailAction(string Label, string Url);

/// <param name="Sent">It went out; false in test mode or when the mail server refused it.</param>
/// <param name="Detail">Why it did not go out, in Spanish; null when sent.</param>
public record EmailSendResult(bool Sent, string? Detail);

/// <summary>
/// Sends the system's emails. SMTP when the server is configured (Email:Smtp); otherwise a test sender that only
/// records them. Never throws for a failure of the mail server: it answers with the reason.
/// </summary>
public interface IEmailSender
{
    bool TestMode { get; }

    Task<EmailSendResult> SendAsync(EmailMessage message, CancellationToken ct);
}
