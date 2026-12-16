using System.Text.Json;
using CleanCom.Application.Common;
using CleanCom.Domain.Common;
using CleanCom.Domain.People;
using CleanCom.Domain.Time;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Invitados;

/// <summary>
/// "Eliminar mi cuenta" (docs/03-reglas-de-negocio.md, Eliminar la cuenta): the personal data of the invitado is
/// anonymized everywhere it was kept, the account cannot sign in again and the record goes de baja. Pedidos, tickets and
/// amounts stay, without anything that identifies the person, for the fiscal records and the KPIs.
/// </summary>
public class AccountDeletionService(ICleanComDbContext db, MeService me, IInvitadoAccounts accounts, IBusinessClock clock)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>What the bitácora shows instead of an erased value.</summary>
    public const string ErasedValue = "(dato eliminado)";

    public async Task DeleteMineAsync(CancellationToken ct)
    {
        var id = await me.OwnIdAsync(ct);
        var etapas = await db.Pedidos.Where(p => p.InvitadoId == id && p.Active).Select(p => p.Etapa).ToListAsync(ct);
        AccountDeletion.EnsureCanDelete(etapas.Count(AccountDeletion.BlocksDeletion));

        var invitado = await db.Invitados.Include(i => i.Addresses).FirstAsync(i => i.Id == id, ct);
        var name = invitado.Name;
        var phones = new[] { invitado.WhatsAppPhone, invitado.OtherPhone }.Where(p => !string.IsNullOrWhiteSpace(p)).Cast<string>().ToList();
        var userId = invitado.UserId;
        var addressIds = invitado.Addresses.Select(a => a.Id).ToList();

        AccountDeletion.Anonymize(invitado, clock.UtcNow);
        invitado.Addresses.ForEach(AccountDeletion.Anonymize);
        await db.SaveChangesAsync(ct);

        // Free text written about the invitado or by them.
        var pedidoIds = await db.Pedidos.Where(p => p.InvitadoId == id).Select(p => p.Id).ToListAsync(ct);
        await db.Pedidos.Where(p => p.InvitadoId == id).ExecuteUpdateAsync(s => s.SetProperty(p => p.DriverNotes, (string?)null), ct);
        await db.Paradas.Where(p => p.PedidoId != null && pedidoIds.Contains(p.PedidoId.Value))
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Notes, (string?)null).SetProperty(p => p.CloseNotes, (string?)null), ct);
        await db.Contacts.Where(c => c.InvitadoId == id).ExecuteUpdateAsync(s => s.SetProperty(c => c.Note, (string?)null), ct);
        await db.Avisos.Where(a => a.InvitadoId == id).ExecuteUpdateAsync(s => s
            .SetProperty(a => a.Phone, (string?)null)
            .SetProperty(a => a.Values, "")
            .SetProperty(a => a.Title, (string?)null)
            .SetProperty(a => a.Text, ""), ct);
        await db.DispositivosPush.Where(d => d.InvitadoId == id).ExecuteUpdateAsync(s => s
            .SetProperty(d => d.Token, "")
            .SetProperty(d => d.Active, false), ct);

        // Office notices and pedido notes keep what happened, with the name and phones taken out.
        foreach (var notice in await db.AvisosOficina.Where(a => a.InvitadoId == id).ToListAsync(ct))
        {
            notice.Text = Erase(notice.Text, name, phones);
        }
        foreach (var evento in await db.PedidoEventos.Where(e => pedidoIds.Contains(e.PedidoId) && e.Note != null).ToListAsync(ct))
        {
            evento.Note = Erase(evento.Note!, name, phones);
        }

        // Before the bitácora is cleaned, since anonymizing the user writes its own entry.
        if (userId is { } user)
        {
            await accounts.AnonymizeAsync(user, phones, ct);
        }

        // The bitácora of the invitado, its addresses and its user loses the values; of its pedidos, the notes.
        var logs = await db.ChangeLogs.Where(l =>
                (l.EntityType == "Invitado" && l.EntityId == id) ||
                (l.OwnerType == "Invitado" && l.OwnerId == id) ||
                (l.EntityType == "Address" && addressIds.Contains(l.EntityId)) ||
                (userId != null && l.EntityType == "User" && l.EntityId == userId) ||
                (userId != null && l.OwnerType == "User" && l.OwnerId == userId) ||
                (l.EntityType == "Pedido" && pedidoIds.Contains(l.EntityId)))
            .ToListAsync(ct);
        foreach (var log in logs)
        {
            var onlyNotes = log.EntityType == "Pedido";
            var changes = JsonSerializer.Deserialize<List<FieldChange>>(log.Changes, Json) ?? [];
            log.Changes = JsonSerializer.Serialize(
                changes.Select(c => onlyNotes && c.Field != "DriverNotes" ? c : c with
                {
                    Before = c.Before is null ? null : ErasedValue,
                    After = c.After is null ? null : ErasedValue,
                }),
                Json);
        }
        await db.SaveChangesAsync(ct);
    }

    private static string Erase(string text, string name, IEnumerable<string> phones)
    {
        var result = string.IsNullOrWhiteSpace(name) ? text : text.Replace(name, AccountDeletion.DeletedName, StringComparison.OrdinalIgnoreCase);
        return phones.Aggregate(result, (t, p) => t.Replace(p, ErasedValue, StringComparison.Ordinal));
    }
}
