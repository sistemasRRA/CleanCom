
using CleanCom.Application.Common;
using CleanCom.Application.Invitados;
using CleanCom.Application.Operations;
using CleanCom.Application.Pedidos;
using CleanCom.Domain.Common;
using CleanCom.Domain.Crm;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Pedidos;
using CleanCom.Domain.People;
using CleanCom.Domain.Time;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Crm;

/// <summary>
/// Clientes (CRM): status of each invitado, the "Llamar hoy" list, contacts and follow-up
/// (docs/03-reglas-de-negocio.md, CRM). The status is calculated with <see cref="CrmRules"/> and saved by
/// <see cref="CrmSnapshotService"/>, so the list filters and pages in SQL.
/// </summary>
public class CrmService(
    ICleanComDbContext db,
    ISettingService settings,
    IBusinessClock clock,
    InvitadoService invitados,
    PedidoService pedidos,
    IValidator<SaveContactRequest> contactValidator,
    IValidator<SaveSeguimientoRequest> seguimientoValidator,
    IInvitadoAccounts accounts,
    CrmInvitadoService profile,
    CrmSnapshotService snapshots)
{
    /// <param name="callToday">Only "Llamar hoy": le toca or en riesgo, their ruta comes tomorrow, no future contact date, not "do not contact".</param>
    /// <param name="page">1-based; a page past the end returns the last one.</param>
    /// <param name="pageSize">Rows per page, from 1 to <see cref="MaxPageSize"/>.</param>
    /// <param name="type">Only invitados of this type (cliente final, convenio, empresa, tienda interna).</param>
    /// <param name="account">Only invitados with their app account in this state.</param>
    public async Task<CrmListDto> ListAsync(bool callToday, CrmStatus? status, int? rutaId, string? q, CancellationToken ct, int page = 1, int pageSize = DefaultPageSize,
        InvitadoType? type = null, AppAccountState? account = null)
    {
        var today = clock.Today;
        await snapshots.RefreshAsync(null, ct);
        var all = Saved();
        var inCallToday = await CallTodayAsync(all, today, ct);

        // Filtering, counting, ordering and paging run in SQL on the saved status.
        var counts = await all.Where(r => r.Invitado.Type != InvitadoType.TiendaInterna)
            .GroupBy(r => r.Status).Select(g => new { g.Key, Count = g.Count() }).ToListAsync(ct);
        var callTodayCount = await inCallToday.CountAsync(ct);

        var rows = callToday ? inCallToday : all;
        if (status is not null)
        {
            rows = rows.Where(r => r.Status == status);
        }
        if (rutaId is not null)
        {
            rows = rows.Where(r => r.Snapshot.RutaId == rutaId);
        }
        if (type is not null)
        {
            rows = rows.Where(r => r.Invitado.Type == type);
        }
        var blocked = await accounts.BlockedUserIdsAsync(ct);
        rows = account switch
        {
            AppAccountState.SinApp => rows.Where(r => r.Invitado.UserId == null && r.Invitado.InvitedToAppAt == null),
            AppAccountState.Invitado => rows.Where(r => r.Invitado.UserId == null && r.Invitado.InvitedToAppAt != null),
            AppAccountState.Activa => rows.Where(r => r.Invitado.UserId != null && !blocked.Contains(r.Invitado.UserId.Value)),
            AppAccountState.Bloqueada => rows.Where(r => r.Invitado.UserId != null && blocked.Contains(r.Invitado.UserId.Value)),
            _ => rows,
        };
        var text = q?.Trim() ?? "";
        if (text.Length >= 2)
        {
            var digits = new string(text.Where(char.IsAsciiDigit).ToArray());
            rows = rows.Where(r => r.Invitado.Name.Contains(text)
                || (r.Snapshot.Neighborhood != null && r.Snapshot.Neighborhood.Contains(text))
                || (digits.Length >= 4 && r.Invitado.WhatsAppPhone.Contains(digits)));
        }

        var rowCount = await rows.CountAsync(ct);
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var currentPage = Math.Clamp(page, 1, Math.Max(1, (rowCount + size - 1) / size));
        // Who needs attention first: le toca, en riesgo, nuevo, activo, prospecto, inactivo.
        var pageRows = await rows
            .OrderBy(r => r.Status == CrmStatus.LeToca ? 0 : r.Status == CrmStatus.EnRiesgo ? 1 : r.Status == CrmStatus.Nuevo ? 2
                : r.Status == CrmStatus.Activo ? 3 : r.Status == CrmStatus.Prospecto ? 4 : 5)
            .ThenBy(r => r.Snapshot.SuggestedVisit == null)
            .ThenBy(r => r.Snapshot.SuggestedVisit)
            .ThenBy(r => r.Invitado.Name)
            .Skip((currentPage - 1) * size).Take(size)
            .ToListAsync(ct);

        return new CrmListDto(
            today,
            counts.Sum(c => c.Count),
            callTodayCount,
            Enum.GetValues<CrmStatus>().Select(s => new CrmStatusCountDto(s, counts.FirstOrDefault(c => c.Key == s)?.Count ?? 0)).ToList(),
            pageRows.Select(r => ToDto(r, today, blocked)).ToList(),
            rowCount, currentPage, size);
    }

    /// <summary>How many are in "Llamar hoy" (the office home), with the same rule as the list, counted in SQL.</summary>
    public async Task<int> CallTodayCountAsync(CancellationToken ct)
    {
        await snapshots.RefreshAsync(null, ct);
        return await (await CallTodayAsync(Saved(), clock.Today, ct)).CountAsync(ct);
    }

    /// <summary>
    /// Le toca or en riesgo whose ruta comes tomorrow (not a día inhábil), or sent to reactivation from Clientes y
    /// fuentes; never "do not contact", tiendas internas or with a future contact date.
    /// </summary>
    private async Task<IQueryable<SavedRow>> CallTodayAsync(IQueryable<SavedRow> rows, DateOnly today, CancellationToken ct)
    {
        var tomorrow = today.AddDays(1);
        var working = !await db.NonWorkingDays.AnyAsync(d => d.Active && d.Date == tomorrow, ct);
        var bit = CrmSnapshot.Bit(tomorrow.DayOfWeek);
        return rows.Where(r =>
            !r.Invitado.DoNotContact && r.Invitado.Type != InvitadoType.TiendaInterna
            && (r.Invitado.NextContactOn == null || r.Invitado.NextContactOn <= today)
            && ((working && (r.Status == CrmStatus.LeToca || r.Status == CrmStatus.EnRiesgo) && (r.Snapshot.VisitDays & bit) != 0)
                || (r.Invitado.CallRequestedOn != null && r.Invitado.CallRequestedOn <= today)));
    }

    /// <summary>Active invitados with their saved status; the office's manual status wins over the calculated one.</summary>
    private IQueryable<SavedRow> Saved() =>
        from i in db.Invitados.AsNoTracking()
        where i.Active
        join s in db.CrmSnapshots.AsNoTracking() on i.Id equals s.InvitadoId
        select new SavedRow { Invitado = i, Snapshot = s, Status = i.ManualStatus ?? s.Status };

    private sealed class SavedRow
    {
        public required Invitado Invitado { get; init; }
        public required CrmSnapshot Snapshot { get; init; }
        public CrmStatus Status { get; init; }
    }

    private static CrmRowDto ToDto(SavedRow r, DateOnly today, IReadOnlyCollection<int> blocked)
    {
        var i = r.Invitado;
        var s = r.Snapshot;
        var why = i.ManualStatus is null ? s.Why : $"Estatus fijado por oficina (calculado: {Name(s.Status)}). {s.Why}";
        return new CrmRowDto(i.Id, i.Name, i.WhatsAppPhone, i.Type, s.Neighborhood, s.ZonaCode, s.RutaCode,
            r.Status, i.ManualStatus is not null, why, s.ServiceCount, s.FrequencyDays, s.LastService, s.LeTocaDate,
            s.SuggestedVisit, s.NextRecoleccion, i.NextContactOn, i.DoNotContact, i.CallRequestedOn is { } requested && requested <= today,
            InvitadoAccount.State(i.UserId is not null, i.UserId is { } u && !blocked.Contains(u), i.InvitedToAppAt));
    }

    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 200;

    /// <summary>The requested page, clamped: size between 1 and <see cref="MaxPageSize"/>, page between 1 and the last one.</summary>
    public static (IReadOnlyList<T> Rows, int Page, int PageSize) Paginate<T>(IReadOnlyList<T> rows, int page, int pageSize)
    {
        var size = Math.Clamp(pageSize, 1, MaxPageSize);
        var lastPage = Math.Max(1, (rows.Count + size - 1) / size);
        var current = Math.Clamp(page, 1, lastPage);
        return (rows.Skip((current - 1) * size).Take(size).ToList(), current, size);
    }

    public async Task<CrmFichaDto> FichaAsync(int id, CancellationToken ct)
    {
        var invitado = await db.Invitados.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id && i.Active, ct)
            ?? throw new NotFoundException($"El invitado {id} no existe.");
        await snapshots.RefreshAsync(id, ct);
        var row = ToDto(await Saved().FirstAsync(r => r.Invitado.Id == id, ct), clock.Today, await accounts.BlockedUserIdsAsync(ct));
        var contacts = await db.Contacts.AsNoTracking()
            .Where(c => c.InvitadoId == id && c.Active)
            .OrderByDescending(c => c.ContactedAt)
            .Select(c => new ContactDto(c.Id, c.Channel, c.Result, c.Note, c.NextContactOn, c.ContactedAt))
            .ToListAsync(ct);
        var history = (await pedidos.ListAsync(DateOnly.MinValue, null, id, ct)).OrderByDescending(p => p.RecoleccionDate).ToList();
        return new CrmFichaDto(await invitados.GetAsync(id, ct), row, invitado.ManualStatus, invitado.FixedFrequencyDays, history, contacts,
            await profile.ValueAsync(id, ct), await profile.AccountAsync(invitado, ct));
    }

    /// <summary>
    /// Records a call or WhatsApp. Without a date, the next contact follows the result (settings); "no contactar" marks
    /// the invitado so they leave "Llamar hoy". Either way they leave the list until the next contact date.
    /// </summary>
    public async Task<CrmFichaDto> AddContactAsync(int id, SaveContactRequest r, CancellationToken ct)
    {
        await contactValidator.ValidateAndThrowAsync(r, ct);
        var invitado = await db.Invitados.FirstOrDefaultAsync(i => i.Id == id && i.Active, ct)
            ?? throw new NotFoundException($"El invitado {id} no existe.");
        var today = clock.Today;
        if (r.NextContactOn is { } chosen && chosen <= today)
        {
            throw new DomainException("La fecha para volver a contactar debe ser posterior a hoy.");
        }

        var days = new FollowUpDays(
            await settings.GetIntegerAsync(SettingKeys.CrmNoAnswerDays, ct),
            await settings.GetIntegerAsync(SettingKeys.CrmCallLaterDays, ct),
            await settings.GetIntegerAsync(SettingKeys.CrmNotNowDays, ct));
        var next = r.NextContactOn ?? Contact.DefaultNextContact(r.Result, today, days);

        db.Contacts.Add(new Contact
        {
            InvitadoId = id,
            Channel = r.Channel,
            Result = r.Result,
            Note = string.IsNullOrWhiteSpace(r.Note) ? null : r.Note.Trim(),
            NextContactOn = next,
            ContactedAt = clock.UtcNow,
        });
        invitado.NextContactOn = next;
        // The reactivation call was made.
        invitado.CallRequestedOn = null;
        if (r.Result == ContactResult.NoContactar)
        {
            invitado.DoNotContact = true;
        }
        await db.SaveChangesAsync(ct);
        return await FichaAsync(id, ct);
    }

    public async Task<CrmFichaDto> UpdateSeguimientoAsync(int id, SaveSeguimientoRequest r, CancellationToken ct)
    {
        await seguimientoValidator.ValidateAndThrowAsync(r, ct);
        var invitado = await db.Invitados.FirstOrDefaultAsync(i => i.Id == id && i.Active, ct)
            ?? throw new NotFoundException($"El invitado {id} no existe.");
        invitado.ManualStatus = r.ManualStatus;
        invitado.FixedFrequencyDays = r.FixedFrequencyDays;
        invitado.NextContactOn = r.NextContactOn;
        invitado.DoNotContact = r.DoNotContact;
        await db.SaveChangesAsync(ct);
        return await FichaAsync(id, ct);
    }

    /// <summary>The status name inside a sentence.</summary>
    private static string Name(CrmStatus s) => s switch
    {
        CrmStatus.LeToca => "le toca",
        CrmStatus.EnRiesgo => "en riesgo",
        _ => s.ToString().ToLowerInvariant(),
    };
}
