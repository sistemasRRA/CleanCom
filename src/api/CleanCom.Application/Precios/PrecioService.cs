using CleanCom.Application.Common;
using CleanCom.Application.Operations;
using CleanCom.Domain.Catalogs;
using CleanCom.Domain.Common;
using CleanCom.Domain.Operations;
using CleanCom.Domain.Precios;
using CleanCom.Domain.Promociones;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace CleanCom.Application.Precios;

/// <summary>
/// Precios (docs/pantallas/oficina/precios.md) and the quote of Responder rápido and the invitado app
/// (docs/03-reglas-de-negocio.md, Precios y cotización).
/// </summary>
public class PrecioService(ICleanComDbContext db, ISettingService settings, IValidator<SavePreciosRequest> validator)
{
    /// <param name="forInvitado">The invitado app: without the promotions of the office.</param>
    public async Task<PreciosDto> ListAsync(bool forInvitado, CancellationToken ct)
    {
        var lineas = await db.LineasServicio.AsNoTracking().Where(l => l.Active)
            .OrderBy(l => l.SortOrder).ThenBy(l => l.Name).ToListAsync(ct);
        var precios = await db.Precios.AsNoTracking().Where(p => p.Active)
            .OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync(ct);
        var groups = lineas
            .Select(l => new PrecioGroupDto(l.Id, l.Name, l.Icon,
                precios.Where(p => p.LineaServicioId == l.Id).Select(p => new PrecioDto(p.Id, p.Name, p.Amount, p.Unit)).ToList()))
            // The invitado app shows only groups with something to quote.
            .Where(g => !forInvitado || g.Items.Count > 0)
            .ToList();
        var promociones = forInvitado ? [] : await PromocionesAsync(lineas, ct);
        return new PreciosDto(groups, await settings.GetAsync(SettingKeys.CotizacionNote, null, ct), promociones, PrecioDefaults.ListName);
    }

    public async Task<PreciosDto> SaveAsync(SavePreciosRequest r, CancellationToken ct)
    {
        await validator.ValidateAndThrowAsync(r, ct);
        var lineas = await db.LineasServicio.ToListAsync(ct);
        var precios = await db.Precios.Where(p => p.Active).ToListAsync(ct);
        var kept = new HashSet<int>();
        var keptPrecios = new HashSet<int>();

        foreach (var (group, index) in r.Groups.Select((g, i) => (g, i)))
        {
            var name = group.Name.Trim();
            var linea = group.LineaServicioId is { } id
                ? lineas.FirstOrDefault(l => l.Id == id) ?? throw new NotFoundException($"La línea de servicio {id} no existe.")
                : lineas.FirstOrDefault(l => string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase));
            if (lineas.Any(l => l != linea && string.Equals(l.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                throw new ConflictException($"Ya existe la línea de servicio {name}.");
            }
            if (linea is null)
            {
                linea = new LineaServicio();
                db.LineasServicio.Add(linea);
                lineas.Add(linea);
            }
            linea.Name = name;
            linea.Icon = string.IsNullOrWhiteSpace(group.Icon) ? null : group.Icon.Trim();
            linea.SortOrder = index + 1;
            linea.Active = true;

            foreach (var (item, order) in group.Items.Select((x, i) => (x, i)))
            {
                var precio = item.Id is { } precioId
                    ? precios.FirstOrDefault(p => p.Id == precioId) ?? throw new NotFoundException($"El precio {precioId} no existe.")
                    : new Precio();
                if (item.Id is null)
                {
                    db.Precios.Add(precio);
                }
                precio.LineaServicio = linea;
                precio.Name = item.Name.Trim();
                precio.Amount = item.Amount;
                precio.Unit = item.Unit;
                precio.SortOrder = order + 1;
                if (item.Id is { } savedId)
                {
                    keptPrecios.Add(savedId);
                }
            }
            if (linea.Id != 0)
            {
                kept.Add(linea.Id);
            }
        }

        // Left out: baja lógica. A group left out is its línea de servicio.
        foreach (var precio in precios.Where(p => !keptPrecios.Contains(p.Id)))
        {
            precio.Active = false;
        }
        foreach (var linea in lineas.Where(l => l.Id != 0 && l.Active && !kept.Contains(l.Id)))
        {
            linea.Active = false;
        }

        await db.SaveChangesAsync(ct);
        await SaveNoteAsync(r.Note, ct);
        return await ListAsync(false, ct);
    }

    /// <summary>
    /// "Regresar a la lista original": the líneas and garments of <see cref="PrecioDefaults"/>. Líneas with an earlier
    /// name are renamed; the garments of now are given de baja. Líneas not in the list are left as they are.
    /// </summary>
    public async Task<PreciosDto> RestoreAsync(CancellationToken ct)
    {
        await LoadDefaultsAsync(db, ct);
        return await ListAsync(false, ct);
    }

    /// <summary>Loads the original list; also used at startup the first time, while there is no price at all.</summary>
    public static async Task LoadDefaultsAsync(ICleanComDbContext db, CancellationToken ct)
    {
        var lineas = await db.LineasServicio.ToListAsync(ct);
        foreach (var precio in await db.Precios.Where(p => p.Active).ToListAsync(ct))
        {
            precio.Active = false;
        }
        var order = 0;
        foreach (var group in PrecioDefaults.Groups)
        {
            var linea = lineas.FirstOrDefault(l => Same(l.Name, group.Name))
                ?? lineas.FirstOrDefault(l => group.Aliases.Any(a => Same(l.Name, a)));
            if (linea is null)
            {
                linea = new LineaServicio();
                db.LineasServicio.Add(linea);
            }
            linea.Name = group.Name;
            linea.Icon = group.Icon;
            linea.SortOrder = ++order;
            linea.Active = true;
            var place = 0;
            foreach (var (name, amount, unit) in group.Items)
            {
                db.Precios.Add(new Precio { LineaServicio = linea, Name = name, Amount = amount, Unit = unit, SortOrder = ++place });
            }
        }
        // Líneas that are not in the list go after it.
        foreach (var linea in lineas.Where(l => !PrecioDefaults.Groups.Any(g => Same(l.Name, g.Name))))
        {
            linea.SortOrder = ++order;
        }
        await db.SaveChangesAsync(ct);
    }

    /// <param name="forInvitado">The invitado app quotes without promotions or discounts.</param>
    public async Task<CotizacionDto> QuoteAsync(CotizarRequest r, bool forInvitado, CancellationToken ct)
    {
        if (r.Items is null || r.Items.Count == 0)
        {
            throw new DomainException("Agrega al menos una prenda a la cotización.");
        }
        if (forInvitado && (r.PromocionId is not null || r.DiscountPercent is not null || r.DiscountAmount is not null))
        {
            throw new DomainException("Los descuentos se aplican al recibir tu pedido.");
        }
        var (items, lineaNames) = await ItemsAsync(r.Items, ct);

        CotizacionPromocion? promocion = null;
        if (r.PromocionId is { } promocionId)
        {
            var p = await db.Promociones.AsNoTracking().FirstOrDefaultAsync(x => x.Id == promocionId && x.Active, ct)
                ?? throw new NotFoundException($"La promoción {promocionId} no existe o está inactiva.");
            var lineaName = p.LineaServicioId is { } lineaId
                ? await db.LineasServicio.AsNoTracking().Where(l => l.Id == lineaId).Select(l => l.Name).FirstOrDefaultAsync(ct)
                : null;
            promocion = new CotizacionPromocion(p.Id, p.Name, p.DiscountType, p.Value, p.LineaServicioId, lineaName, p.MinimumAmount);
        }
        var manual = r.DiscountPercent is not null || r.DiscountAmount is not null
            ? new CotizacionManualDiscount(r.DiscountPercent, r.DiscountAmount)
            : null;

        var cotizacion = CotizacionRules.Calculate(items, promocion, manual);
        var note = await settings.GetAsync(SettingKeys.CotizacionNote, null, ct);
        return new CotizacionDto(
            cotizacion.Lines.Select(l => new CotizacionLineDto(l.PrecioId, l.Name, l.LineaServicioId, lineaNames[l.LineaServicioId], l.Quantity, l.Unit, l.Amount, l.Total)).ToList(),
            cotizacion.Subtotal, cotizacion.Discount, cotizacion.DiscountLabel, cotizacion.DiscountNotApplied, cotizacion.Total,
            cotizacion.Garments, cotizacion.Lines.Select(l => l.LineaServicioId).Distinct().ToList(), CotizacionRules.Text(cotizacion, note));
    }

    /// <summary>
    /// The prendas of a pedido priced with the current list, without discounts (Agendar and the invitado app). Null
    /// without prendas.
    /// </summary>
    public async Task<Cotizacion?> EstimateAsync(IReadOnlyList<CotizarItemRequest>? prendas, CancellationToken ct)
    {
        if (prendas is null || prendas.Count == 0)
        {
            return null;
        }
        var (items, _) = await ItemsAsync(prendas, ct);
        return CotizacionRules.Calculate(items, null, null);
    }

    /// <summary>The items with their current price (repeated ones together) and the names of their líneas.</summary>
    private async Task<(List<CotizacionItem> Items, Dictionary<int, string> LineaNames)> ItemsAsync(IReadOnlyList<CotizarItemRequest> requested, CancellationToken ct)
    {
        var ids = requested.Select(i => i.PrecioId).Distinct().ToList();
        var precios = await db.Precios.AsNoTracking().Include(p => p.LineaServicio)
            .Where(p => ids.Contains(p.Id) && p.Active && p.LineaServicio!.Active).ToDictionaryAsync(p => p.Id, ct);
        var items = requested
            .GroupBy(i => i.PrecioId)
            .Select(g => precios.TryGetValue(g.Key, out var p)
                ? new CotizacionItem(p.Id, p.Name, p.LineaServicioId, p.Amount, p.Unit, g.Sum(i => i.Quantity))
                : throw new NotFoundException($"El precio {g.Key} no existe o ya no está en la lista."))
            .ToList();
        var lineaNames = precios.Values.DistinctBy(p => p.LineaServicioId).ToDictionary(p => p.LineaServicioId, p => p.LineaServicio!.Name);
        return (items, lineaNames);
    }

    private async Task<IReadOnlyList<CotizacionPromocionDto>> PromocionesAsync(IReadOnlyList<LineaServicio> lineas, CancellationToken ct)
    {
        var promociones = await db.Promociones.AsNoTracking()
            .Where(p => p.Active && (p.DiscountType == DiscountType.Porcentaje || p.DiscountType == DiscountType.Monto))
            .OrderBy(p => p.Name).ToListAsync(ct);
        return promociones.Select(p =>
        {
            var label = p.DiscountType == DiscountType.Porcentaje ? $"{p.Value:0.##}%" : CotizacionRules.Money(p.Value);
            if (p.LineaServicioId is { } lineaId && lineas.FirstOrDefault(l => l.Id == lineaId) is { } linea)
            {
                label += $" en {linea.Name}";
            }
            if (p.MinimumAmount is { } minimum)
            {
                label += $", desde {CotizacionRules.Money(minimum)}";
            }
            return new CotizacionPromocionDto(p.Id, p.Name, label, p.DiscountType, p.Value, p.LineaServicioId, p.MinimumAmount);
        }).ToList();
    }

    private async Task SaveNoteAsync(string? note, CancellationToken ct)
    {
        var text = note?.Trim() ?? "";
        if (text != await settings.GetAsync(SettingKeys.CotizacionNote, null, ct))
        {
            await settings.ChangeAsync(new ChangeSettingRequest(SettingKeys.CotizacionNote, text, null, "Desde Precios"), ct);
        }
    }

    private static bool Same(string a, string b) => string.Equals(a.Trim(), b, StringComparison.OrdinalIgnoreCase);
}
