using CleanCom.Application.Access;
using CleanCom.Application.Agenda;
using CleanCom.Application.Avisos;
using CleanCom.Application.Chofer;
using CleanCom.Application.Inicio;
using CleanCom.Application.Invitados;
using CleanCom.Application.Kpis;
using CleanCom.Application.Pedidos;
using CleanCom.Application.PostalCodes;
using CleanCom.Application.Catalogs;
using CleanCom.Application.Crm;
using CleanCom.Application.Fleet;
using CleanCom.Application.Operations;
using CleanCom.Application.Panel;
using CleanCom.Application.ParadasFijas;
using CleanCom.Application.Promociones;
using CleanCom.Application.Rutas;
using CleanCom.Application.Tracking;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace CleanCom.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Default FluentValidation messages in Spanish; field names come from WithName in each validator.
        ValidatorOptions.Global.LanguageManager.Culture = new System.Globalization.CultureInfo("es-MX");
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, ServiceLifetime.Singleton);

        services.AddScoped<ISettingService, SettingService>();
        services.AddScoped<CatalogService>();
        services.AddScoped<ZonaService>();
        services.AddScoped<OperadorService>();
        services.AddScoped<ZonaLocator>();
        services.AddScoped<AgendaService>();
        services.AddScoped<InvitadoService>();
        services.AddScoped<MeService>();
        services.AddScoped<AccountDeletionService>();
        services.AddScoped<CleanCom.Application.Legal.LegalService>();
        services.AddScoped<InvitadoAgendaService>();
        services.AddScoped<PedidoService>();
        services.AddScoped<PostalCodeService>();
        services.AddScoped<CleanCom.Application.Precios.PrecioService>();
        services.AddScoped<CleanCom.Application.Precios.LlegamosService>();
        services.AddScoped<CrmService>();
        services.AddScoped<CrmSnapshotService>();
        services.AddScoped<ChoferService>();
        services.AddScoped<FijaCalendar>();
        services.AddScoped<ParadaFijaService>();
        services.AddScoped<RutaDiaService>();
        services.AddScoped<RutaAutoOptimizer>();
        services.AddScoped<PedidoBoardService>();
        services.AddScoped<PlantaService>();
        services.AddScoped<ChoferVisitService>();
        services.AddScoped<ChoferShiftService>();
        services.AddScoped<CleanCom.Application.Evidencias.EvidenciasService>();
        services.AddScoped<CleanCom.Application.Evidencias.CorteCajaService>();
        services.AddScoped<ClientesFuentesService>();
        services.AddScoped<CrmInvitadoService>();
        services.AddScoped<ChangeLogs.ChangeLogService>();
        services.AddScoped<EvidenceService>();
        services.AddSingleton<LiveLocations>();
        services.AddScoped<LocationService>();
        services.AddScoped<ChoferPreviewService>();
        services.AddScoped<UnidadService>();
        services.AddScoped<Fleet.FleetNoticeEmailer>();
        services.AddScoped<Kpis.KpiRedAlerter>();
        services.AddScoped<PanelService>();
        services.AddScoped<InicioService>();
        services.AddScoped<BeneficioService>();
        services.AddScoped<PromocionService>();
        services.AddScoped<AvisoService>();
        services.AddScoped<AvisoDispatcher>();
        services.AddScoped<PlantillaService>();
        services.AddScoped<KpiCalculator>();
        services.AddScoped<KpiService>();
        services.AddScoped<KpiGoalService>();
        services.AddScoped<Checklist.ChecklistItemService>();
        services.AddScoped<Catalogs.FormaPagoService>();
        services.AddScoped<Checklist.ShiftChecklistService>();
        services.AddScoped<Checklist.ShiftChecklistMonitor>();
        services.AddScoped<Chofer.SucursalQueries>();
        services.AddScoped<Chofer.SucursalHandoffService>();
        return services;
    }
}
