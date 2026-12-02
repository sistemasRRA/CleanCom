using CleanCom.Application.Agenda;
using CleanCom.Application.Avisos;
using CleanCom.Application.Common;
using CleanCom.Application.Crm;
using CleanCom.Application.Fleet;
using CleanCom.Application.Panel;
using CleanCom.Domain.Access;
using CleanCom.Domain.Agenda;
using CleanCom.Domain.Pedidos;
using CleanCom.Domain.Time;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Inicio;

/// <summary>
/// The office home (docs/pantallas/oficina/inicio.md): a few numbers of the day, each one taken from the screen that
/// owns it (Panel del día, agenda, bell, CRM, Unidades), so the home never counts differently from that screen.
/// </summary>
public class InicioService(
    ICleanComDbContext db,
    IBusinessClock clock,
    PanelService panel,
    AgendaService agenda,
    AvisoService avisos,
    CrmService crm,
    UnidadService unidades)
{
    /// <summary>Today and the next two days.</summary>
    public const int CupoDays = 3;

    /// <param name="permissions">"screen:level" of the user's role.</param>
    /// <param name="avisosScope">Which notices of the bell the user sees; null when none.</param>
    public async Task<InicioDto> GetAsync(IReadOnlyList<string> permissions, AvisosOficinaScope? avisosScope, CancellationToken ct)
    {
        bool Sees(params string[] screens) => screens.Any(s => Permissions.Allows(permissions, s, AccessLevel.View));
        var today = clock.Today;

        // Only the Panel's rutas and pending tray (not its 7 days' load, latest visits or fleet).
        var day = Sees(Screens.PanelDelDia, Screens.Rutas) ? await panel.SummaryAsync(ct) : null;
        InicioOperacionDto? operacion = null;
        if (day is not null)
        {
            var i = day.Indicators;
            operacion = new InicioOperacionDto(
                day.Rutas.Count(r => r.Paradas > 0),
                day.Rutas.Sum(r => r.Paradas),
                day.Rutas.Sum(r => r.Closed),
                i.Recolecciones, i.RecoleccionesPlanned, i.Entregas, i.EntregasPlanned,
                day.Rutas.Count(r => r.Alerts.Count > 0),
                day.Pending.PastOpen.Count + day.Pending.ReadyWithoutEntrega.Count + day.Pending.LongInPlanta.Count);
        }

        IReadOnlyList<InicioCupoDto>? cupo = null;
        if (Sees(Screens.Agendar))
        {
            var board = await agenda.BoardAsync(today, CupoDays, ct);
            cupo = board.Days
                .Select(d => new InicioCupoDto(d.Date, d.Label, d.NonWorking, d.Rutas.Sum(r => r.Occupied), d.Rutas.Sum(r => r.Cupo)))
                .ToList();
        }

        // What the Panel's summary already brings is not asked again.
        var nonWorking = day is not null
            ? day.NonWorkingReason
            : await db.NonWorkingDays.AsNoTracking().Where(d => d.Active && d.Date == today).Select(d => d.Reason).FirstOrDefaultAsync(ct);
        int? inPlanta = null;
        if (Sees(Screens.Pedidos, Screens.TicketsEnPlanta))
        {
            inPlanta = day?.Indicators.InPlanta
                ?? await db.Pedidos.CountAsync(p => p.Active && (p.Etapa == PedidoEtapa.EnPlanta || p.Etapa == PedidoEtapa.Listo), ct);
        }

        return new InicioDto(
            today,
            AgendaCalculator.Format(today),
            nonWorking,
            operacion,
            cupo,
            avisosScope is { } scope ? await avisos.OficinaPendingCountAsync(scope, ct) : null,
            Sees(Screens.ClientesCrm) ? await crm.CallTodayCountAsync(ct) : null,
            Sees(Screens.Unidades) ? (await unidades.ListAsync(false, ct)).WithPending : null,
            inPlanta);
    }
}
