using CleanCom.Domain.Common;
using CleanCom.Domain.Access;
using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Crm;
using CleanCom.Domain.Fleet;
using CleanCom.Domain.Geography;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Pedidos;
using CleanCom.Domain.People;
using CleanCom.Domain.Kpis;
using CleanCom.Domain.Promociones;
using CleanCom.Domain.Avisos;
using CleanCom.Domain.Routing;
using CleanCom.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanCom.Infrastructure.Persistence;

/// <summary>
/// Fixed date for seed data, so migrations do not change on every build.
/// </summary>
internal static class Seed
{
    public static readonly DateTimeOffset Date = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
}

internal class SettingConfig : IEntityTypeConfiguration<Setting>
{
    public void Configure(EntityTypeBuilder<Setting> e)
    {
        e.ToTable("Settings");
        e.Property(x => x.Key).HasMaxLength(100);
        e.Property(x => x.Value).HasMaxLength(500);
        e.Property(x => x.Note).HasMaxLength(500);
        e.HasIndex(x => new { x.Key, x.EffectiveFrom });

        e.HasData(SettingCatalog.Definitions.Take(SettingCatalog.SeededCount).Select((d, i) => new Setting
        {
            Id = i + 1,
            Key = d.Key,
            Type = d.Type,
            Value = d.InitialValue,
            EffectiveFrom = Seed.Date,
            CreatedAt = Seed.Date,
            Note = "Valor inicial",
        }));
    }
}

internal class RutaConfig : IEntityTypeConfiguration<Ruta>
{
    public void Configure(EntityTypeBuilder<Ruta> e)
    {
        e.ToTable("Rutas");
        e.Property(x => x.Code).HasMaxLength(10);
        e.Property(x => x.Name).HasMaxLength(100);
        e.Property(x => x.Color).HasMaxLength(7);
        e.HasIndex(x => x.Code).IsUnique();
    }
}

internal class ZonaConfig : IEntityTypeConfiguration<Zona>
{
    public void Configure(EntityTypeBuilder<Zona> e)
    {
        e.ToTable("Zonas");
        e.Property(x => x.Code).HasMaxLength(20);
        e.Property(x => x.Polygon).HasColumnType("geography");
        e.HasIndex(x => x.Code).IsUnique();
        e.HasOne(x => x.Ruta).WithMany(r => r.Zonas).HasForeignKey(x => x.RutaId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.ZonaNucleo).WithMany().HasForeignKey(x => x.ZonaNucleoId).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.VisitDays).WithOne().HasForeignKey(d => d.ZonaId).OnDelete(DeleteBehavior.Cascade);
        e.Ignore(x => x.IsExtension);
    }
}

internal class ZonaVisitDayConfig : IEntityTypeConfiguration<ZonaVisitDay>
{
    public void Configure(EntityTypeBuilder<ZonaVisitDay> e)
    {
        e.ToTable("ZonaVisitDays");
        e.Property(x => x.Active).HasDefaultValue(true);
        // One row per zona and day, active or not: a day that comes back reactivates its row.
        e.HasIndex(x => new { x.ZonaId, x.DayOfWeek }).IsUnique();
    }
}

internal class PostalCodeCoverageConfig : IEntityTypeConfiguration<PostalCodeCoverage>
{
    public void Configure(EntityTypeBuilder<PostalCodeCoverage> e)
    {
        e.ToTable("PostalCodeCoverage");
        e.Property(x => x.PostalCode).HasMaxLength(5).IsFixedLength();
        e.Property(x => x.Neighborhood).HasMaxLength(150);
        e.Property(x => x.Borough).HasMaxLength(100);
        e.Property(x => x.Active).HasDefaultValue(true);
        // Unique among active rows: a colonia given de baja can be added again.
        e.HasIndex(x => new { x.PostalCode, x.Neighborhood }).IsUnique().HasFilter("[active] = 1");
        e.HasOne(x => x.Zona).WithMany().HasForeignKey(x => x.ZonaId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class LugarConfig : IEntityTypeConfiguration<Lugar>
{
    public void Configure(EntityTypeBuilder<Lugar> e)
    {
        e.ToTable("Lugares");
        e.Property(x => x.Name).HasMaxLength(150);
        e.Property(x => x.Address).HasMaxLength(300);
        e.Property(x => x.OpeningHours).HasMaxLength(200);
        e.Property(x => x.Location).HasColumnType("geography");

        e.HasData(new
        {
            Id = 1,
            Name = "Leones",
            Type = LugarType.Base,
            Address = "Calz. de los Leones 165, Los Alpes, Álvaro Obregón, 01710",
            Location = Geo.CreatePoint(19.3608092, -99.1968494),
            Active = true,
            CreatedAt = Seed.Date,
        });
    }
}

internal class ParadaTypeConfig : IEntityTypeConfiguration<ParadaType>
{
    public void Configure(EntityTypeBuilder<ParadaType> e)
    {
        e.ToTable("ParadaTypes");
        e.Property(x => x.Name).HasMaxLength(100);
        e.Property(x => x.RequiredFields).HasMaxLength(1000);
        e.HasIndex(x => x.Name).IsUnique();

        e.HasData(
            new ParadaType { Id = 1, Name = "Convenio", CreatedAt = Seed.Date },
            new ParadaType { Id = 2, Name = "Insumos", CreatedAt = Seed.Date },
            new ParadaType { Id = 3, Name = "Traspaso", CreatedAt = Seed.Date });
    }
}

internal class PrecioConfig : IEntityTypeConfiguration<CleanCom.Domain.Precios.Precio>
{
    public void Configure(EntityTypeBuilder<CleanCom.Domain.Precios.Precio> e)
    {
        e.ToTable("Precios");
        e.Property(x => x.Name).HasMaxLength(150);
        e.Property(x => x.Amount).HasPrecision(12, 2);
        e.HasOne(x => x.LineaServicio).WithMany().HasForeignKey(x => x.LineaServicioId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.LineaServicioId, x.SortOrder });
    }
}

internal class PedidoPrendaConfig : IEntityTypeConfiguration<CleanCom.Domain.Precios.PedidoPrenda>
{
    public void Configure(EntityTypeBuilder<CleanCom.Domain.Precios.PedidoPrenda> e)
    {
        e.ToTable("PedidoPrendas");
        e.Property(x => x.Name).HasMaxLength(150);
        e.Property(x => x.Quantity).HasPrecision(8, 2);
        e.Property(x => x.ReceivedQuantity).HasPrecision(8, 2);
        e.Property(x => x.Amount).HasPrecision(12, 2);
        e.HasOne(x => x.Pedido).WithMany(p => p.Prendas).HasForeignKey(x => x.PedidoId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.LineaServicio).WithMany().HasForeignKey(x => x.LineaServicioId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => x.PedidoId);
    }
}

internal class LineaServicioConfig : IEntityTypeConfiguration<LineaServicio>
{
    public void Configure(EntityTypeBuilder<LineaServicio> e)
    {
        e.ToTable("LineasServicio");
        e.Property(x => x.Name).HasMaxLength(100);
        e.Property(x => x.Icon).HasMaxLength(16);
        e.HasIndex(x => x.Name).IsUnique();

        // Processing days per línea are pending confirmation (docs/09-pendientes.md); meanwhile Planta.DiasProceso applies.
        e.HasData(
            new LineaServicio { Id = 1, Name = "Tintorería", CreatedAt = Seed.Date },
            new LineaServicio { Id = 2, Name = "Lavandería", CreatedAt = Seed.Date },
            new LineaServicio { Id = 3, Name = "Planchaduría", CreatedAt = Seed.Date },
            new LineaServicio { Id = 4, Name = "Sastrería", CreatedAt = Seed.Date },
            new LineaServicio { Id = 5, Name = "Calzado", CreatedAt = Seed.Date });
    }
}

internal class NonWorkingDayConfig : IEntityTypeConfiguration<NonWorkingDay>
{
    public void Configure(EntityTypeBuilder<NonWorkingDay> e)
    {
        e.ToTable("NonWorkingDays");
        e.Property(x => x.Reason).HasMaxLength(200);
        e.Property(x => x.Active).HasDefaultValue(true);
        // Unique among active rows: a day given de baja can be marked again.
        e.HasIndex(x => x.Date).IsUnique().HasFilter("[active] = 1");
    }
}

internal class ReasonConfig : IEntityTypeConfiguration<Reason>
{
    public void Configure(EntityTypeBuilder<Reason> e)
    {
        e.ToTable("Reasons");
        e.Property(x => x.Text).HasMaxLength(200);
        e.HasIndex(x => new { x.Type, x.Text }).IsUnique();
    }
}

internal class OperadorConfig : IEntityTypeConfiguration<Operador>
{
    public void Configure(EntityTypeBuilder<Operador> e)
    {
        e.ToTable("Operadores");
        e.Property(x => x.Name).HasMaxLength(150);
        e.Property(x => x.Phone).HasMaxLength(20);
        e.HasOne(x => x.UsualRuta).WithMany().HasForeignKey(x => x.UsualRutaId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.UsualUnidad).WithMany().HasForeignKey(x => x.UsualUnidadId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => x.UserId).IsUnique().HasFilter("[user_id] IS NOT NULL");
    }
}

internal class RoleConfig : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> e)
    {
        e.Property(x => x.DisplayName).HasMaxLength(60);
        e.HasData(Roles.System.Select(r => new Role
        {
            Id = r.Id,
            Name = r.Key,
            NormalizedName = r.Key.ToUpperInvariant(),
            DisplayName = r.Name,
            ConcurrencyStamp = $"role-{r.Key.ToLowerInvariant()}",
        }));
    }
}

internal class RolePermissionConfig : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> e)
    {
        e.ToTable("RolePermissions");
        e.Property(x => x.Screen).HasMaxLength(50);
        e.HasIndex(x => new { x.RoleId, x.Screen }).IsUnique();
        e.HasOne<Role>().WithMany().HasForeignKey(x => x.RoleId).OnDelete(DeleteBehavior.Cascade);

        e.HasData(Permissions.Initial.Select((p, i) => new RolePermission
        {
            Id = i + 1,
            RoleId = p.RoleId,
            Screen = p.Screen,
            Level = p.Level,
            CreatedAt = Seed.Date,
        }));
        e.HasData(Permissions.InitialSpecial.Select((p, i) => new RolePermission
        {
            Id = Permissions.SpecialSeedFirstId + i,
            RoleId = p.RoleId,
            Screen = p.Screen,
            Level = p.Level,
            CreatedAt = Seed.Date,
        }));
    }
}

internal class RefreshTokenConfig : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> e)
    {
        e.ToTable("RefreshTokens");
        e.Property(x => x.TokenHash).HasMaxLength(64);
        e.HasIndex(x => x.TokenHash).IsUnique();
        e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal class InvitadoConfig : IEntityTypeConfiguration<Invitado>
{
    public void Configure(EntityTypeBuilder<Invitado> e)
    {
        e.ToTable("Invitados");
        e.Property(x => x.Name).HasMaxLength(150);
        e.Property(x => x.WhatsAppPhone).HasMaxLength(10).IsFixedLength();
        e.Property(x => x.OtherPhone).HasMaxLength(20);
        e.Property(x => x.Email).HasMaxLength(150);
        e.Property(x => x.HowFoundUs).HasMaxLength(100);
        e.Property(x => x.Campaign).HasMaxLength(100);
        e.Property(x => x.ReceivesWhatsApp).HasDefaultValue(true);
        e.Property(x => x.ReceivesPush).HasDefaultValue(true);
        e.Property(x => x.Notes).HasMaxLength(1000);
        // One active ficha per WhatsApp: the app signs in with it and the office searches by it.
        // Invitados given de baja keep their number, and it can be captured again.
        e.HasIndex(x => x.WhatsAppPhone).IsUnique().HasFilter("[active] = 1");
        e.HasIndex(x => x.Name);
        e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => x.UserId).IsUnique().HasFilter("[user_id] IS NOT NULL");
        e.HasMany(x => x.Addresses).WithOne(d => d.Invitado).HasForeignKey(d => d.InvitadoId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class CrmSnapshotConfig : IEntityTypeConfiguration<CrmSnapshot>
{
    public void Configure(EntityTypeBuilder<CrmSnapshot> e)
    {
        e.ToTable("CrmSnapshots");
        e.HasKey(x => x.InvitadoId);
        e.Property(x => x.InvitadoId).ValueGeneratedNever();
        e.HasOne<Invitado>().WithOne().HasForeignKey<CrmSnapshot>(x => x.InvitadoId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.Why).HasMaxLength(500);
        e.Property(x => x.RutaCode).HasMaxLength(10);
        e.Property(x => x.ZonaCode).HasMaxLength(20);
        e.Property(x => x.Neighborhood).HasMaxLength(150);
        e.HasIndex(x => x.Status);
        e.HasIndex(x => x.EvaluatedOn);
    }
}

internal class AddressConfig : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> e)
    {
        e.ToTable("Addresses");
        e.Property(x => x.Label).HasMaxLength(50);
        e.Property(x => x.Street).HasMaxLength(200);
        e.Property(x => x.ExteriorNumber).HasMaxLength(20);
        e.Property(x => x.InteriorNumber).HasMaxLength(20);
        e.Property(x => x.PostalCode).HasMaxLength(5).IsFixedLength();
        e.Property(x => x.Neighborhood).HasMaxLength(150);
        e.Property(x => x.Borough).HasMaxLength(100);
        e.Property(x => x.References).HasMaxLength(500);
        e.Property(x => x.Location).HasColumnType("geography");
        e.HasOne(x => x.Zona).WithMany().HasForeignKey(x => x.ZonaId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class PedidoConfig : IEntityTypeConfiguration<Pedido>
{
    public void Configure(EntityTypeBuilder<Pedido> e)
    {
        e.ToTable("Pedidos");
        // Rows created before baja lógica existed start active.
        e.Property(x => x.Active).HasDefaultValue(true);
        e.Property(x => x.DriverNotes).HasMaxLength(500);
        e.HasOne(x => x.Invitado).WithMany().HasForeignKey(x => x.InvitadoId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Address).WithMany().HasForeignKey(x => x.AddressId).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.LineasServicio).WithOne().HasForeignKey(l => l.PedidoId).OnDelete(DeleteBehavior.Cascade);
        e.HasIndex(x => new { x.Etapa, x.RecoleccionDate });
        e.HasMany(x => x.Eventos).WithOne().HasForeignKey(v => v.PedidoId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class PedidoEventoConfig : IEntityTypeConfiguration<PedidoEvento>
{
    public void Configure(EntityTypeBuilder<PedidoEvento> e)
    {
        e.ToTable("PedidoEventos");
        e.Property(x => x.Note).HasMaxLength(1000);
        e.HasOne<Reason>().WithMany().HasForeignKey(x => x.ReasonId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.PedidoId, x.CreatedAt });
    }
}

internal class TicketConfig : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> e)
    {
        e.ToTable("Tickets");
        e.Property(x => x.Folio).HasMaxLength(40);
        e.Property(x => x.Amount).HasPrecision(12, 2);
        e.HasIndex(x => x.Folio).IsUnique().HasFilter("[active] = 1");
        e.HasIndex(x => new { x.PedidoId, x.State });
        e.HasOne(x => x.Pedido).WithMany().HasForeignKey(x => x.PedidoId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.LineaServicio).WithMany().HasForeignKey(x => x.LineaServicioId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class PedidoLineaServicioConfig : IEntityTypeConfiguration<PedidoLineaServicio>
{
    public void Configure(EntityTypeBuilder<PedidoLineaServicio> e)
    {
        e.ToTable("PedidoLineasServicio");
        e.HasKey(x => new { x.PedidoId, x.LineaServicioId });
        e.HasOne(x => x.LineaServicio).WithMany().HasForeignKey(x => x.LineaServicioId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class RutaDiaConfig : IEntityTypeConfiguration<RutaDia>
{
    public void Configure(EntityTypeBuilder<RutaDia> e)
    {
        e.ToTable("RutaDias");
        // One per ruta and date; the agenda lock relies on it.
        e.HasIndex(x => new { x.RutaId, x.Date }).IsUnique();
        e.HasOne(x => x.Ruta).WithMany().HasForeignKey(x => x.RutaId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Unidad).WithMany().HasForeignKey(x => x.UnidadId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Operador).WithMany().HasForeignKey(x => x.OperadorId).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.Paradas).WithOne(p => p.RutaDia).HasForeignKey(p => p.RutaDiaId).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.Viajes).WithOne(v => v.RutaDia).HasForeignKey(v => v.RutaDiaId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.ShiftStartLocalId).HasMaxLength(64);
        e.Property(x => x.ShiftEndLocalId).HasMaxLength(64);
        e.Property(x => x.LunchStartLocalId).HasMaxLength(64);
        e.Property(x => x.LunchEndLocalId).HasMaxLength(64);
        e.Property(x => x.OrderStamp).HasMaxLength(32);
        e.Property(x => x.SuggestedOrder).HasMaxLength(1000);
        e.Property(x => x.SuggestionText).HasMaxLength(500);
    }
}

internal class CorteCajaConfig : IEntityTypeConfiguration<CorteCaja>
{
    public void Configure(EntityTypeBuilder<CorteCaja> e)
    {
        e.ToTable("CortesCaja");
        e.Property(x => x.ChoferNotes).HasMaxLength(500);
        e.Property(x => x.OfficeNotes).HasMaxLength(1000);
        e.Property(x => x.ReopenReason).HasMaxLength(500);
        e.Property(x => x.Folio).HasMaxLength(30);
        e.HasIndex(x => x.Folio).IsUnique().HasFilter("[folio] IS NOT NULL");
        // One per shift.
        e.HasIndex(x => x.RutaDiaId).IsUnique();
        e.HasIndex(x => x.Date);
        e.HasOne(x => x.RutaDia).WithMany().HasForeignKey(x => x.RutaDiaId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<CleanCom.Domain.People.Operador>().WithMany().HasForeignKey(x => x.OperadorId).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.Lines).WithOne().HasForeignKey(l => l.CorteCajaId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class CorteCajaLineConfig : IEntityTypeConfiguration<CorteCajaLine>
{
    public void Configure(EntityTypeBuilder<CorteCajaLine> e)
    {
        e.ToTable("CorteCajaLines");
        e.Property(x => x.Declared).HasPrecision(12, 2);
        e.Property(x => x.Registered).HasPrecision(12, 2);
        e.Property(x => x.Pos).HasPrecision(12, 2);
        e.HasIndex(x => new { x.CorteCajaId, x.FormaPagoId }).IsUnique();
        e.HasOne(x => x.FormaPago).WithMany().HasForeignKey(x => x.FormaPagoId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class ParadaConfig : IEntityTypeConfiguration<Parada>
{
    public void Configure(EntityTypeBuilder<Parada> e)
    {
        e.ToTable("Paradas");
        // Rows created before baja lógica existed start active.
        e.Property(x => x.Active).HasDefaultValue(true);
        e.Property(x => x.Notes).HasMaxLength(500);
        e.HasOne(x => x.Pedido).WithMany().HasForeignKey(x => x.PedidoId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Address).WithMany().HasForeignKey(x => x.AddressId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Lugar).WithMany().HasForeignKey(x => x.LugarId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.RutaDiaId, x.Kind });
        e.Property(x => x.Title).HasMaxLength(150);
        e.Property(x => x.Activity).HasMaxLength(200);
        e.Property(x => x.AddressText).HasMaxLength(300);
        e.Property(x => x.Location).HasColumnType("geography");
        e.Property(x => x.ArrivedLocation).HasColumnType("geography");
        e.Property(x => x.EnCaminoLocation).HasColumnType("geography");
        // Rows created before placement existed are placed by routing.
        e.Property(x => x.Placement).HasDefaultValue(ParadaPlacement.Automatica).HasSentinel(ParadaPlacement.Automatica);
        e.HasOne(x => x.ParadaFija).WithMany().HasForeignKey(x => x.ParadaFijaId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Viaje).WithMany().HasForeignKey(x => x.ViajeId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.ParadaFijaId, x.RutaDiaId });
        e.Property(x => x.ClosedLocation).HasColumnType("geography");
        e.Property(x => x.CloseNotes).HasMaxLength(1000);
        e.Property(x => x.CloseLocalId).HasMaxLength(64);
        e.HasOne<Reason>().WithMany().HasForeignKey(x => x.NoRealizadaReasonId).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.Evidence).WithOne(v => v.Parada).HasForeignKey(v => v.ParadaId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class EvidenceConfig : IEntityTypeConfiguration<Evidence>
{
    public void Configure(EntityTypeBuilder<Evidence> e)
    {
        e.ToTable("Evidence");
        e.Property(x => x.FilePath).HasMaxLength(300);
        e.Property(x => x.ContentType).HasMaxLength(100);
        e.Property(x => x.LocalId).HasMaxLength(64);
        e.Property(x => x.Location).HasColumnType("geography");
        e.HasIndex(x => x.LocalId).IsUnique().HasFilter("[local_id] IS NOT NULL");
        e.HasIndex(x => new { x.ParadaId, x.Kind });
    }
}

internal class ChoferLocationConfig : IEntityTypeConfiguration<ChoferLocation>
{
    public void Configure(EntityTypeBuilder<ChoferLocation> e)
    {
        e.ToTable("ChoferLocations");
        e.Property(x => x.Location).HasColumnType("geography");
        e.HasOne(x => x.RutaDia).WithMany().HasForeignKey(x => x.RutaDiaId).OnDelete(DeleteBehavior.Restrict);
        // The recorrido of a ruta in order, and its last position after a restart.
        e.HasIndex(x => new { x.RutaDiaId, x.RecordedAt });
    }
}

internal class ReferencePaymentConfig : IEntityTypeConfiguration<ReferencePayment>
{
    public void Configure(EntityTypeBuilder<ReferencePayment> e)
    {
        e.ToTable("ReferencePayments");
        e.Property(x => x.Amount).HasPrecision(12, 2);
        e.HasOne<Parada>().WithMany().HasForeignKey(x => x.ParadaId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => x.ParadaId);
        e.HasOne(x => x.FormaPago).WithMany().HasForeignKey(x => x.FormaPagoId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class FormaPagoConfig : IEntityTypeConfiguration<FormaPago>
{
    public void Configure(EntityTypeBuilder<FormaPago> e)
    {
        e.ToTable("FormasPago");
        e.Property(x => x.Name).HasMaxLength(50);
        // One turned off (inactive) can be added again with the same name.
        e.HasIndex(x => x.Name).IsUnique().HasFilter("[active] = 1");
        // The initial catalog; the office edits it in Operación › Formas de pago.
        e.HasData(FormaPago.Defaults.Select((f, i) => new FormaPago
        {
            Id = f.Id,
            Name = f.Name,
            SortOrder = (i + 1) * 10,
            Active = f.Active,
            CreatedAt = Seed.Date,
        }));
    }
}

internal class ViajeConfig : IEntityTypeConfiguration<Viaje>
{
    public void Configure(EntityTypeBuilder<Viaje> e)
    {
        e.ToTable("Viajes");
        e.Property(x => x.Name).HasMaxLength(150);
        e.Property(x => x.Carried).HasMaxLength(500);
        e.HasOne<ParadaFija>().WithMany().HasForeignKey(x => x.ParadaFijaId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class ParadaFijaConfig : IEntityTypeConfiguration<ParadaFija>
{
    public void Configure(EntityTypeBuilder<ParadaFija> e)
    {
        e.ToTable("ParadasFijas");
        e.Ignore(x => x.ActivePasos);
        e.Ignore(x => x.IsVuelta);
        // Rows created before the tipo de parada existed start as cliente final; office corrects them.
        e.Property(x => x.Category).HasDefaultValue(ParadaCategory.ClienteFinal).HasSentinel(ParadaCategory.ClienteFinal);
        e.Property(x => x.Name).HasMaxLength(150);
        e.Property(x => x.Carried).HasMaxLength(500);
        e.Property(x => x.SiteContact).HasMaxLength(150);
        e.Property(x => x.SitePhone).HasMaxLength(20);
        e.Property(x => x.DriverNotes).HasMaxLength(500);
        e.HasIndex(x => x.Name).IsUnique().HasFilter("[active] = 1");
        e.HasOne(x => x.Ruta).WithMany().HasForeignKey(x => x.RutaId).OnDelete(DeleteBehavior.Restrict);
        // Stored as JSON in one column (["Monday","Thursday"]); changing the days never deletes rows.
        e.PrimitiveCollection(x => x.Days).HasMaxLength(100);
        e.HasMany(x => x.Pasos).WithOne().HasForeignKey(x => x.ParadaFijaId).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.Exceptions).WithOne().HasForeignKey(x => x.ParadaFijaId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class ParadaFijaPasoConfig : IEntityTypeConfiguration<ParadaFijaPaso>
{
    public void Configure(EntityTypeBuilder<ParadaFijaPaso> e)
    {
        e.ToTable("ParadaFijaPasos");
        e.Property(x => x.Address).HasMaxLength(300);
        e.Property(x => x.Location).HasColumnType("geography");
        e.Property(x => x.Activity).HasMaxLength(200);
        e.Property(x => x.Notes).HasMaxLength(500);
        e.Property(x => x.Kind).HasMaxLength(30);
        e.Property(x => x.Turno).HasMaxLength(30);
        e.HasOne(x => x.Lugar).WithMany().HasForeignKey(x => x.LugarId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.ParadaFijaId, x.Order }).IsUnique().HasFilter("[active] = 1");
    }
}

internal class ParadaFijaExceptionConfig : IEntityTypeConfiguration<ParadaFijaException>
{
    public void Configure(EntityTypeBuilder<ParadaFijaException> e)
    {
        e.ToTable("ParadaFijaExceptions");
        e.Property(x => x.Reason).HasMaxLength(200);
        e.HasIndex(x => new { x.ParadaFijaId, x.Date }).IsUnique().HasFilter("[active] = 1");
    }
}

internal class PostalCodeConfig : IEntityTypeConfiguration<PostalCode>
{
    public void Configure(EntityTypeBuilder<PostalCode> e)
    {
        e.ToTable("PostalCodes");
        e.Property(x => x.Code).HasMaxLength(5).IsFixedLength();
        e.Property(x => x.Settlement).HasMaxLength(150);
        e.Property(x => x.SettlementType).HasMaxLength(50);
        e.Property(x => x.Borough).HasMaxLength(100);
        e.Property(x => x.City).HasMaxLength(100);
        e.Property(x => x.State).HasMaxLength(60);
        e.Property(x => x.StateCode).HasMaxLength(2);
        e.Property(x => x.BoroughCode).HasMaxLength(3);
        e.Property(x => x.SettlementId).HasMaxLength(4);
        e.Property(x => x.AreaType).HasMaxLength(20);
        // How Correos de México identifies a settlement; a new import updates it instead of duplicating it.
        e.HasIndex(x => new { x.StateCode, x.BoroughCode, x.SettlementId }).IsUnique();
        e.HasIndex(x => x.Code);
    }
}

internal class ContactConfig : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> e)
    {
        e.ToTable("Contacts");
        e.Property(x => x.Note).HasMaxLength(1000);
        e.HasOne(x => x.Invitado).WithMany().HasForeignKey(x => x.InvitadoId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.InvitadoId, x.ContactedAt });
    }
}

internal class UnidadConfig : IEntityTypeConfiguration<Unidad>
{
    public void Configure(EntityTypeBuilder<Unidad> e)
    {
        e.ToTable("Unidades");
        // Rows created before the type existed are "Otro".
        e.Property(x => x.Type).HasDefaultValue(UnidadType.Otro).HasSentinel(UnidadType.Otro);
        e.Property(x => x.Plate).HasMaxLength(15);
        e.Property(x => x.Brand).HasMaxLength(60);
        e.Property(x => x.Model).HasMaxLength(60);
        e.Property(x => x.Notes).HasMaxLength(1000);
        e.HasIndex(x => x.Plate).IsUnique().HasFilter("[active] = 1");
        e.HasMany(x => x.Documents).WithOne().HasForeignKey(x => x.UnidadId).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.Events).WithOne().HasForeignKey(x => x.UnidadId).OnDelete(DeleteBehavior.Restrict);
        e.HasMany(x => x.Payments).WithOne().HasForeignKey(x => x.UnidadId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class UnidadDocumentConfig : IEntityTypeConfiguration<UnidadDocument>
{
    public void Configure(EntityTypeBuilder<UnidadDocument> e)
    {
        e.ToTable("UnidadDocuments");
        e.Property(x => x.Description).HasMaxLength(300);
        e.Property(x => x.FilePath).HasMaxLength(300);
        e.Property(x => x.ContentType).HasMaxLength(100);
        e.HasOne<UnidadEvent>().WithMany().HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.UnidadId, x.Kind });
    }
}

internal class UnidadEventConfig : IEntityTypeConfiguration<UnidadEvent>
{
    public void Configure(EntityTypeBuilder<UnidadEvent> e)
    {
        e.ToTable("UnidadEvents");
        e.Property(x => x.Description).HasMaxLength(1000);
        e.Property(x => x.Amount).HasPrecision(12, 2);
        e.HasOne<RecurringPayment>().WithMany().HasForeignKey(x => x.RecurringPaymentId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.UnidadId, x.Date });
        e.Property(x => x.LocalId).HasMaxLength(64);
        e.HasIndex(x => x.LocalId).IsUnique().HasFilter("[local_id] IS NOT NULL");
    }
}

internal class RecurringPaymentConfig : IEntityTypeConfiguration<RecurringPayment>
{
    public void Configure(EntityTypeBuilder<RecurringPayment> e)
    {
        e.ToTable("RecurringPayments");
        e.Property(x => x.Concept).HasMaxLength(150);
        e.Property(x => x.Amount).HasPrecision(12, 2);
    }
}

internal class FleetAlertRuleConfig : IEntityTypeConfiguration<FleetAlertRule>
{
    public void Configure(EntityTypeBuilder<FleetAlertRule> e)
    {
        e.ToTable("FleetAlertRules");
        e.Property(x => x.DaysBefore).HasMaxLength(100);
        e.Property(x => x.Recipients).HasMaxLength(500);
        e.Property(x => x.Channels).HasMaxLength(100);
        e.HasIndex(x => x.Event).IsUnique();

        // docs/03-reglas-de-negocio.md, Flota. Verificación also notifies when its window starts; a falla, at once.
        (FleetAlertEvent Event, string Days)[] initial =
        [
            (FleetAlertEvent.Verificacion, "15,0"),
            (FleetAlertEvent.Seguro, "30,7,0"),
            (FleetAlertEvent.PagoRecurrente, "15,3"),
            (FleetAlertEvent.TarjetaCirculacion, "30"),
            (FleetAlertEvent.Servicio, "15,0"),
            (FleetAlertEvent.Falla, "0"),
        ];
        e.HasData(initial.Select((r, i) => new FleetAlertRule
        {
            Id = i + 1,
            Event = r.Event,
            DaysBefore = r.Days,
            Recipients = Roles.Administracion,
            Channels = "Correo,Web",
            CreatedAt = Seed.Date,
        }));
    }
}

internal class AccessCodeConfig : IEntityTypeConfiguration<AccessCode>
{
    public void Configure(EntityTypeBuilder<AccessCode> e)
    {
        e.ToTable("AccessCodes");
        e.Property(x => x.Phone).HasMaxLength(10).IsFixedLength();
        e.Property(x => x.CodeHash).HasMaxLength(64);
        // The newest code of a phone, and the codes of the last hour.
        e.HasIndex(x => new { x.Phone, x.CreatedAt });
    }
}

internal class PasswordResetConfig : IEntityTypeConfiguration<PasswordReset>
{
    public void Configure(EntityTypeBuilder<PasswordReset> e)
    {
        e.ToTable("PasswordResets");
        e.Property(x => x.TokenHash).HasMaxLength(64);
        e.HasIndex(x => x.TokenHash).IsUnique();
        // The links of a user in the last hour, and closing the open ones.
        e.HasIndex(x => new { x.UserId, x.CreatedAt });
        e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class PromocionConfig : IEntityTypeConfiguration<Promocion>
{
    public void Configure(EntityTypeBuilder<Promocion> e)
    {
        e.ToTable("Promociones");
        e.Property(x => x.Name).HasMaxLength(100);
        e.Property(x => x.Value).HasPrecision(10, 2);
        e.Property(x => x.MinimumAmount).HasPrecision(12, 2);
        e.Property(x => x.Description).HasMaxLength(300);
        e.Property(x => x.Condition).HasMaxLength(500);
        e.HasIndex(x => new { x.Programa, x.Name }).IsUnique().HasFilter("[active] = 1");
        e.HasOne<LineaServicio>().WithMany().HasForeignKey(x => x.LineaServicioId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<LineaServicio>().WithMany().HasForeignKey(x => x.TriggerLineaServicioId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<FormaPago>().WithMany().HasForeignKey(x => x.FormaPagoId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class BeneficioConfig : IEntityTypeConfiguration<Beneficio>
{
    public void Configure(EntityTypeBuilder<Beneficio> e)
    {
        e.ToTable("Beneficios");
        // Codes are never reused, not even after a baja.
        e.Property(x => x.Code).HasMaxLength(20);
        e.HasIndex(x => x.Code).IsUnique();
        e.HasIndex(x => new { x.InvitadoId, x.PromocionId });
        e.HasIndex(x => x.PedidoId);
        e.HasOne(x => x.Promocion).WithMany().HasForeignKey(x => x.PromocionId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<Invitado>().WithMany().HasForeignKey(x => x.InvitadoId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<Pedido>().WithMany().HasForeignKey(x => x.PedidoId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<Pedido>().WithMany().HasForeignKey(x => x.GrantedByPedidoId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class PlantillaConfig : IEntityTypeConfiguration<Plantilla>
{
    public void Configure(EntityTypeBuilder<Plantilla> e)
    {
        e.ToTable("Plantillas");
        e.Property(x => x.MetaName).HasMaxLength(100);
        e.Property(x => x.WhatsAppText).HasMaxLength(1024);
        e.Property(x => x.PushTitle).HasMaxLength(65);
        e.Property(x => x.PushText).HasMaxLength(240);
        e.HasIndex(x => x.Evento).IsUnique();
    }
}

internal class AvisoConfig : IEntityTypeConfiguration<Aviso>
{
    public void Configure(EntityTypeBuilder<Aviso> e)
    {
        e.ToTable("Avisos");
        e.Property(x => x.Phone).HasMaxLength(20);
        e.Property(x => x.MetaName).HasMaxLength(100);
        e.Property(x => x.Values).HasMaxLength(1000);
        e.Property(x => x.Title).HasMaxLength(65);
        e.Property(x => x.Text).HasMaxLength(1024);
        e.Property(x => x.Detail).HasMaxLength(500);
        // The sender reads the pending ones; the pedido history and the repeat check read by pedido.
        e.HasIndex(x => x.State);
        e.HasIndex(x => new { x.PedidoId, x.Evento });
        e.HasOne(x => x.Pedido).WithMany().HasForeignKey(x => x.PedidoId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<Invitado>().WithMany().HasForeignKey(x => x.InvitadoId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class DispositivoPushConfig : IEntityTypeConfiguration<DispositivoPush>
{
    public void Configure(EntityTypeBuilder<DispositivoPush> e)
    {
        e.ToTable("DispositivosPush");
        e.Property(x => x.Token).HasMaxLength(200);
        e.Property(x => x.Platform).HasMaxLength(20);
        e.Property(x => x.Active).HasDefaultValue(true);
        e.HasIndex(x => x.Token).IsUnique();
        e.HasIndex(x => x.InvitadoId);
        e.HasOne<Invitado>().WithMany().HasForeignKey(x => x.InvitadoId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class AvisoOficinaConfig : IEntityTypeConfiguration<AvisoOficina>
{
    public void Configure(EntityTypeBuilder<AvisoOficina> e)
    {
        e.ToTable("AvisosOficina");
        e.Property(x => x.Text).HasMaxLength(500);
        e.HasIndex(x => x.AttendedAt);
        e.HasOne<Invitado>().WithMany().HasForeignKey(x => x.InvitadoId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<Pedido>().WithMany().HasForeignKey(x => x.PedidoId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<CleanCom.Domain.Fleet.Unidad>().WithMany().HasForeignKey(x => x.UnidadId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<RutaDia>().WithMany().HasForeignKey(x => x.RutaDiaId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class KpiGoalConfig : IEntityTypeConfiguration<KpiGoal>
{
    public void Configure(EntityTypeBuilder<KpiGoal> e)
    {
        e.ToTable("KpiGoals");
        e.Property(x => x.IndicadorKey).HasMaxLength(50);
        e.Property(x => x.Red).HasPrecision(14, 2);
        e.Property(x => x.Green).HasPrecision(14, 2);
        e.Property(x => x.SuperGreen).HasPrecision(14, 2);
        e.HasIndex(x => new { x.IndicadorKey, x.ValidFrom });
        e.HasOne<User>().WithMany().HasForeignKey(x => x.ResponsableUserId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<Ruta>().WithMany().HasForeignKey(x => x.RutaId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class KpiValueConfig : IEntityTypeConfiguration<KpiValue>
{
    public void Configure(EntityTypeBuilder<KpiValue> e)
    {
        e.ToTable("KpiValues");
        e.Property(x => x.IndicadorKey).HasMaxLength(50);
        e.Property(x => x.Value).HasPrecision(14, 2);
        // Read by period: every indicador and ruta of one period at once.
        e.HasIndex(x => new { x.Period, x.PeriodStart, x.IndicadorKey });
        e.HasOne<Ruta>().WithMany().HasForeignKey(x => x.RutaId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal class TravelLegConfig : IEntityTypeConfiguration<TravelLeg>
{
    public void Configure(EntityTypeBuilder<TravelLeg> e)
    {
        e.ToTable("TravelLegs");
        e.Property(x => x.Provider).HasMaxLength(30);
        e.Property(x => x.PairKey).HasMaxLength(60);
        // One kept answer per provider, band and pair: an old one is updated, never duplicated.
        e.HasIndex(x => new { x.Provider, x.Band, x.PairKey }).IsUnique();
    }
}

internal class ChangeLogConfig : IEntityTypeConfiguration<ChangeLog>
{
    public void Configure(EntityTypeBuilder<ChangeLog> e)
    {
        e.ToTable("ChangeLogs");
        e.Property(x => x.EntityType).HasMaxLength(40);
        e.Property(x => x.OwnerType).HasMaxLength(40);
        // The bitácora of a record and of what belongs to it, newest first; and the general one by date.
        e.HasIndex(x => new { x.EntityType, x.EntityId, x.CreatedAt });
        e.HasIndex(x => new { x.OwnerType, x.OwnerId, x.CreatedAt });
        e.HasIndex(x => x.CreatedAt);
    }
}

internal class ChecklistItemConfig : IEntityTypeConfiguration<ChecklistItem>
{
    public void Configure(EntityTypeBuilder<ChecklistItem> e)
    {
        e.ToTable("ChecklistItems");
        e.Property(x => x.Name).HasMaxLength(100);
        e.Property(x => x.Hint).HasMaxLength(200);
        // A point taken out (inactive) can be added again with the same name.
        e.HasIndex(x => x.Name).IsUnique().HasFilter("[active] = 1");

        // The checklist CleanCom asked for (docs/03-reglas-de-negocio.md, Checklist del turno); the office edits it in
        // Operación › Checklist del chofer.
        string[][] points =
        [
            ["Tablero: kilometraje", "Que se lea el kilometraje"],
            ["Tablero: nivel de gasolina", ""],
            ["Testigos del tablero", "Luces de aviso encendidas"],
            ["Estado de la cabina", "Asientos, palanca y limpieza"],
            ["Estado de la caja", "Vacía"],
            ["Frente del vehículo", "Con las placas visibles"],
            ["Costado derecho", ""],
            ["Costado izquierdo", ""],
            ["Trasero del vehículo", "Con la placa visible"],
            ["Estado de las llantas", ""],
            ["Reporte de desperfectos", "Golpes, rayones o fallas nuevas"],
            ["Selfie con uniforme", "Uniforme visible y presentable"],
        ];
        e.HasData(points.Select((p, i) => new ChecklistItem
        {
            Id = i + 1,
            Name = p[0],
            Hint = p[1].Length == 0 ? null : p[1],
            SortOrder = (i + 1) * 10,
            Camera = i == points.Length - 1 ? ChecklistCamera.Frontal : ChecklistCamera.Trasera,
            RequiresPhoto = true,
            AtStart = true,
            AtEnd = true,
            Active = true,
            CreatedAt = Seed.Date,
        }));
    }
}

internal class ShiftChecklistAnswerConfig : IEntityTypeConfiguration<ShiftChecklistAnswer>
{
    public void Configure(EntityTypeBuilder<ShiftChecklistAnswer> e)
    {
        e.ToTable("ShiftChecklistAnswers");
        e.Property(x => x.ItemName).HasMaxLength(100);
        e.Property(x => x.Comment).HasMaxLength(ChecklistRules.MaxCommentLength);
        e.Property(x => x.PhotoPath).HasMaxLength(300);
        e.Property(x => x.PhotoContentType).HasMaxLength(100);
        e.Property(x => x.PhotoLocalId).HasMaxLength(64);
        e.HasOne<RutaDia>().WithMany().HasForeignKey(x => x.RutaDiaId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<ChecklistItem>().WithMany().HasForeignKey(x => x.ChecklistItemId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.RutaDiaId, x.Moment, x.ChecklistItemId }).IsUnique();
    }
}

internal class FleetEmailNoticeConfig : IEntityTypeConfiguration<FleetEmailNotice>
{
    public void Configure(EntityTypeBuilder<FleetEmailNotice> e)
    {
        e.ToTable("FleetEmailNotices");
        e.Property(x => x.Email).HasMaxLength(256);
        e.Property(x => x.Text).HasMaxLength(500);
        e.Property(x => x.EmailDetail).HasMaxLength(500);
        e.HasOne<Unidad>().WithMany().HasForeignKey(x => x.UnidadId).OnDelete(DeleteBehavior.Restrict);
        // What was already emailed today.
        e.HasIndex(x => x.Day);
    }
}

internal class FleetSummaryEmailConfig : IEntityTypeConfiguration<FleetSummaryEmail>
{
    public void Configure(EntityTypeBuilder<FleetSummaryEmail> e)
    {
        e.ToTable("FleetSummaryEmails");
        e.Property(x => x.Email).HasMaxLength(256);
        e.Property(x => x.EmailDetail).HasMaxLength(500);
        // Once a day per address.
        e.HasIndex(x => new { x.Day, x.Email }).IsUnique();
    }
}

internal class KpiRedAlertConfig : IEntityTypeConfiguration<CleanCom.Domain.Kpis.KpiRedAlert>
{
    public void Configure(EntityTypeBuilder<CleanCom.Domain.Kpis.KpiRedAlert> e)
    {
        e.ToTable("KpiRedAlerts");
        e.Property(x => x.IndicadorKey).HasMaxLength(50);
        e.Property(x => x.Email).HasMaxLength(256);
        e.Property(x => x.EmailDetail).HasMaxLength(500);
        e.Property(x => x.Value).HasPrecision(18, 4);
        e.Property(x => x.Green).HasPrecision(18, 4);
        e.HasOne<CleanCom.Domain.Catalogs.Ruta>().WithMany().HasForeignKey(x => x.RutaId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        // Once per indicator, period, ruta and responsable.
        e.HasIndex(x => new { x.Period, x.PeriodStart, x.IndicadorKey, x.RutaId, x.UserId }).IsUnique();
    }
}

internal class ShiftChecklistAlertConfig : IEntityTypeConfiguration<ShiftChecklistAlert>
{
    public void Configure(EntityTypeBuilder<ShiftChecklistAlert> e)
    {
        e.ToTable("ShiftChecklistAlerts");
        e.Property(x => x.Detail).HasMaxLength(1000);
        e.Property(x => x.Recipients).HasMaxLength(1000);
        e.Property(x => x.EmailDetail).HasMaxLength(500);
        e.HasOne<RutaDia>().WithMany().HasForeignKey(x => x.RutaDiaId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.RutaDiaId, x.Moment }).IsUnique();
    }
}

internal class SucursalHandoffConfig : IEntityTypeConfiguration<SucursalHandoff>
{
    public void Configure(EntityTypeBuilder<SucursalHandoff> e)
    {
        e.ToTable("SucursalHandoffs");
        e.Property(x => x.Notes).HasMaxLength(500);
        e.Property(x => x.LocalId).HasMaxLength(64);
        e.Property(x => x.Location).HasColumnType("geography");
        e.HasOne(x => x.RutaDia).WithMany().HasForeignKey(x => x.RutaDiaId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Pedido).WithMany().HasForeignKey(x => x.PedidoId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.Lugar).WithMany().HasForeignKey(x => x.LugarId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.RutaDiaId, x.PedidoId, x.Kind }).IsUnique().HasFilter("[active] = 1");
        e.HasIndex(x => x.PedidoId);
        e.HasIndex(x => x.LocalId).IsUnique().HasFilter("[local_id] IS NOT NULL");
    }
}

internal class SucursalHandoffPhotoConfig : IEntityTypeConfiguration<SucursalHandoffPhoto>
{
    public void Configure(EntityTypeBuilder<SucursalHandoffPhoto> e)
    {
        e.ToTable("SucursalHandoffPhotos");
        e.Property(x => x.FilePath).HasMaxLength(300);
        e.Property(x => x.ContentType).HasMaxLength(100);
        e.Property(x => x.LocalId).HasMaxLength(64);
        e.Property(x => x.Location).HasColumnType("geography");
        e.HasOne<RutaDia>().WithMany().HasForeignKey(x => x.RutaDiaId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<Pedido>().WithMany().HasForeignKey(x => x.PedidoId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.RutaDiaId, x.PedidoId, x.Kind });
        e.HasIndex(x => x.PedidoId);
        e.HasIndex(x => x.LocalId).IsUnique().HasFilter("[local_id] IS NOT NULL");
    }
}

internal class LegalDocumentConfig : IEntityTypeConfiguration<CleanCom.Domain.Legal.LegalDocument>
{
    public void Configure(EntityTypeBuilder<CleanCom.Domain.Legal.LegalDocument> e)
    {
        e.ToTable("LegalDocuments");
        e.Property(x => x.Title).HasMaxLength(CleanCom.Domain.Legal.LegalDocuments.MaxTitle);
        e.Property(x => x.Body).HasMaxLength(CleanCom.Domain.Legal.LegalDocuments.MaxBody);
        // One row per version; a version is never edited.
        e.HasIndex(x => new { x.Type, x.Version }).IsUnique();
    }
}

internal class LegalAcceptanceConfig : IEntityTypeConfiguration<CleanCom.Domain.Legal.LegalAcceptance>
{
    public void Configure(EntityTypeBuilder<CleanCom.Domain.Legal.LegalAcceptance> e)
    {
        e.ToTable("LegalAcceptances");
        e.HasOne(x => x.LegalDocument).WithMany().HasForeignKey(x => x.LegalDocumentId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne<CleanCom.Domain.People.Invitado>().WithMany().HasForeignKey(x => x.InvitadoId).OnDelete(DeleteBehavior.Restrict);
        e.HasIndex(x => new { x.InvitadoId, x.LegalDocumentId }).IsUnique();
    }
}
