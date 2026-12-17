using CleanCom.Domain.Common;
using CleanCom.Application.Common;
using CleanCom.Domain.Access;
using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Crm;
using CleanCom.Domain.Fleet;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Pedidos;
using CleanCom.Domain.People;
using CleanCom.Domain.Kpis;
using CleanCom.Domain.Promociones;
using CleanCom.Domain.Avisos;
using CleanCom.Domain.Routing;
using CleanCom.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Infrastructure.Persistence;

public class CleanComDbContext(DbContextOptions<CleanComDbContext> options)
    : IdentityDbContext<User, Role, int>(options), ICleanComDbContext
{
    public DbSet<Setting> Settings => Set<Setting>();
    public DbSet<Ruta> Rutas => Set<Ruta>();
    public DbSet<Zona> Zonas => Set<Zona>();
    public DbSet<ZonaVisitDay> ZonaVisitDays => Set<ZonaVisitDay>();
    public DbSet<PostalCodeCoverage> Coverage => Set<PostalCodeCoverage>();
    public DbSet<PostalCode> PostalCodes => Set<PostalCode>();
    public DbSet<Lugar> Lugares => Set<Lugar>();
    public DbSet<ParadaType> ParadaTypes => Set<ParadaType>();
    public DbSet<LineaServicio> LineasServicio => Set<LineaServicio>();
    public DbSet<CleanCom.Domain.Precios.Precio> Precios => Set<CleanCom.Domain.Precios.Precio>();
    public DbSet<CleanCom.Domain.Precios.PedidoPrenda> PedidoPrendas => Set<CleanCom.Domain.Precios.PedidoPrenda>();
    public DbSet<NonWorkingDay> NonWorkingDays => Set<NonWorkingDay>();
    public DbSet<Reason> Reasons => Set<Reason>();
    public DbSet<Operador> Operadores => Set<Operador>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<Invitado> Invitados => Set<Invitado>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Pedido> Pedidos => Set<Pedido>();
    public DbSet<RutaDia> RutaDias => Set<RutaDia>();
    public DbSet<Parada> Paradas => Set<Parada>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<CrmSnapshot> CrmSnapshots => Set<CrmSnapshot>();
    public DbSet<ChangeLog> ChangeLogs => Set<ChangeLog>();
    public DbSet<ParadaFija> ParadasFijas => Set<ParadaFija>();
    public DbSet<ParadaFijaException> ParadaFijaExceptions => Set<ParadaFijaException>();
    public DbSet<Viaje> Viajes => Set<Viaje>();
    public DbSet<PedidoEvento> PedidoEventos => Set<PedidoEvento>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Evidence> Evidence => Set<Evidence>();
    public DbSet<ReferencePayment> ReferencePayments => Set<ReferencePayment>();
    public DbSet<CorteCaja> CortesCaja => Set<CorteCaja>();
    public DbSet<ChoferLocation> ChoferLocations => Set<ChoferLocation>();
    public DbSet<Unidad> Unidades => Set<Unidad>();
    public DbSet<UnidadDocument> UnidadDocuments => Set<UnidadDocument>();
    public DbSet<UnidadEvent> UnidadEvents => Set<UnidadEvent>();
    public DbSet<RecurringPayment> RecurringPayments => Set<RecurringPayment>();
    public DbSet<FleetAlertRule> FleetAlertRules => Set<FleetAlertRule>();
    public DbSet<FleetEmailNotice> FleetEmailNotices => Set<FleetEmailNotice>();
    public DbSet<FleetSummaryEmail> FleetSummaryEmails => Set<FleetSummaryEmail>();
    public DbSet<CleanCom.Domain.Kpis.KpiRedAlert> KpiRedAlerts => Set<CleanCom.Domain.Kpis.KpiRedAlert>();
    public DbSet<Promocion> Promociones => Set<Promocion>();
    public DbSet<Beneficio> Beneficios => Set<Beneficio>();
    public DbSet<Plantilla> Plantillas => Set<Plantilla>();
    public DbSet<Aviso> Avisos => Set<Aviso>();
    public DbSet<DispositivoPush> DispositivosPush => Set<DispositivoPush>();
    public DbSet<AvisoOficina> AvisosOficina => Set<AvisoOficina>();
    public DbSet<KpiGoal> KpiGoals => Set<KpiGoal>();
    public DbSet<KpiValue> KpiValues => Set<KpiValue>();
    public DbSet<TravelLeg> TravelLegs => Set<TravelLeg>();
    public DbSet<ChecklistItem> ChecklistItems => Set<ChecklistItem>();
    public DbSet<ShiftChecklistAnswer> ShiftChecklistAnswers => Set<ShiftChecklistAnswer>();
    public DbSet<ShiftChecklistAlert> ShiftChecklistAlerts => Set<ShiftChecklistAlert>();
    public DbSet<SucursalHandoff> SucursalHandoffs => Set<SucursalHandoff>();
    public DbSet<SucursalHandoffPhoto> SucursalHandoffPhotos => Set<SucursalHandoffPhoto>();
    public DbSet<CleanCom.Domain.Legal.LegalDocument> LegalDocuments => Set<CleanCom.Domain.Legal.LegalDocument>();
    public DbSet<CleanCom.Domain.Legal.LegalAcceptance> LegalAcceptances => Set<CleanCom.Domain.Legal.LegalAcceptance>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<AccessCode> AccessCodes => Set<AccessCode>();
    public DbSet<PasswordReset> PasswordResets => Set<PasswordReset>();

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        // Enums are stored as text so the database can be read without the code.
        builder.Properties<SettingValueType>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<LugarType>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ReasonType>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<AccessLevel>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<CleanCom.Domain.Precios.PrecioUnit>().HaveConversion<string>().HaveMaxLength(10);
        builder.Properties<DayOfWeek>().HaveConversion<string>().HaveMaxLength(10);
        builder.Properties<InvitadoType>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<PedidoEtapa>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<PedidoOrigin>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<Turno>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ParadaKind>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ParadaState>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ParadaPlacement>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ParadaCategory>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<PedidoEventoKind>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<TicketState>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<TicketSource>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<EvidenceKind>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<PaymentMethod>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<CrmStatus>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ContactChannel>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ContactResult>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<UnidadState>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<UnidadType>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<UnidadDocumentKind>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<UnidadEventKind>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<FailureSeverity>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<PaymentFrequency>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<FleetAlertEvent>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<PromocionPrograma>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<DiscountType>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<BeneficioOrigin>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<KpiPeriod>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<KpiGoalPeriod>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ShiftMoment>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ChecklistCamera>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<CleanCom.Domain.Legal.LegalDocumentType>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<ChecklistResult>().HaveConversion<string>().HaveMaxLength(30);
        builder.Properties<HandoffKind>().HaveConversion<string>().HaveMaxLength(30);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<User>(e =>
        {
            e.ToTable("Users");
            e.Property(u => u.FullName).HasMaxLength(150);
            e.Property(u => u.PhotoPath).HasMaxLength(300);
            e.Property(u => u.PinHash).HasMaxLength(300);
        });
        builder.Entity<Role>().ToTable("Roles");
        builder.Entity<IdentityUserRole<int>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<int>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<int>>().ToTable("UserLogins");
        builder.Entity<IdentityUserToken<int>>().ToTable("UserTokens");
        builder.Entity<IdentityRoleClaim<int>>().ToTable("RoleClaims");

        builder.ApplyConfigurationsFromAssembly(typeof(CleanComDbContext).Assembly);

        // Last, so it also renames what Identity and the configurations above defined.
        SnakeCaseNaming.Apply(builder);
    }
}
