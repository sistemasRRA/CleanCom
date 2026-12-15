import { useState } from 'react';
import { Link } from 'react-router';
import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { keys } from '../../../shared/api/queryKeys';
import { QueryState } from '../../../shared/components/Page';
import { useNotify } from '../../../shared/components/Toasts';
import { useSession } from '../../../shared/session/Session';
import { copyText, price } from '../../../shared/utils/format';
import { preciosApi, UNIT, type CotizarRequest, type Precio, type PrecioGroup } from '../../precios';

type Manual = { kind: 'percent' | 'amount'; value: string };

const step = (p: Precio) => (p.unit === 'Kg' ? 0.5 : 1);
const normalize = (s: string) => s.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase();

/** "Precios y cotización": the price list with +/- per item; the API adds it up, applies the discount and writes the text. */
export function Cotizador() {
  const { can } = useSession();
  const notify = useNotify();
  const precios = useQuery({ queryKey: keys.precios, queryFn: preciosApi.list });
  const [quantities, setQuantities] = useState<Record<number, number>>({});
  const [filter, setFilter] = useState('');
  const [open, setOpen] = useState<Set<number>>(new Set());
  const [promocionId, setPromocionId] = useState<number | null>(null);
  const [manual, setManual] = useState<Manual>({ kind: 'percent', value: '' });

  const items = Object.entries(quantities)
    .filter(([, q]) => q > 0)
    .map(([id, quantity]) => ({ precioId: Number(id), quantity }));
  const manualValue = Number(manual.value);
  const hasManual = manual.value.trim() !== '' && manualValue > 0;
  const body: CotizarRequest = {
    items,
    promocionId,
    discountPercent: hasManual && manual.kind === 'percent' ? manualValue : null,
    discountAmount: hasManual && manual.kind === 'amount' ? manualValue : null,
  };
  const quote = useQuery({
    queryKey: [...keys.precios, 'cotizar', body],
    queryFn: () => preciosApi.quote(body),
    enabled: items.length > 0,
    placeholderData: keepPreviousData,
    retry: false,
  });
  const cotizacion = items.length > 0 ? quote.data : undefined;

  function add(p: Precio, by: number) {
    setQuantities((q) => {
      const next = Math.max(0, Math.round(((q[p.id] ?? 0) + by) * 100) / 100);
      return { ...q, [p.id]: next };
    });
  }

  function clear() {
    setQuantities({});
    setPromocionId(null);
    setManual({ kind: 'percent', value: '' });
  }

  async function copy() {
    if (!cotizacion) return;
    const copied = await copyText(cotizacion.text);
    notify(copied ? 'Cotización copiada.' : 'El navegador no dejó copiar.', !copied);
  }

  const term = normalize(filter.trim());
  const visible = (g: PrecioGroup) => (term ? g.items.filter((p) => normalize(`${g.name} ${p.name}`).includes(term)) : g.items);
  const isOpen = (g: PrecioGroup) => term !== '' || open.has(g.lineaServicioId);
  const toggle = (id: number) =>
    setOpen((s) => {
      const copy = new Set(s);
      if (!copy.delete(id)) copy.add(id);
      return copy;
    });

  return (
    <QueryState loading={precios.isPending} error={precios.error}>
      {precios.data && (
        <div className="stack cotizador">
          <div className="cotizador__tools">
            <input value={filter} onChange={(e) => setFilter(e.target.value)} placeholder="Buscar prenda o servicio" aria-label="Buscar prenda" />
            {can('precios', 'edit') && <Link to="/precios">Editar precios</Link>}
          </div>

          {precios.data.groups.length === 0 && <div className="empty">Todavía no hay precios. Cárgalos en la pantalla Precios.</div>}

          {precios.data.groups.map((g) => {
            const list = visible(g);
            if (list.length === 0) return null;
            const count = g.items.reduce((n, p) => n + ((quantities[p.id] ?? 0) > 0 ? 1 : 0), 0);
            return (
              <section key={g.lineaServicioId} className="card cotizador__group">
                <button type="button" className="cotizador__group-head" aria-expanded={isOpen(g)} onClick={() => toggle(g.lineaServicioId)}>
                  <span className="cotizador__icon">{g.icon}</span>
                  <strong>{g.name}</strong>
                  <span className="muted">{g.items.length} precios</span>
                  {count > 0 && <span className="badge brand">{count} en la cotización</span>}
                  <span className="cotizador__chevron">{isOpen(g) ? '▾' : '▸'}</span>
                </button>
                {isOpen(g) && (
                  <ul className="cotizador__items">
                    {list.map((p) => {
                      const q = quantities[p.id] ?? 0;
                      return (
                        <li key={p.id} className={q > 0 ? 'chosen' : undefined}>
                          <span>{p.name}</span>
                          <span className="muted">
                            {price(p.amount)} / {UNIT[p.unit]}
                          </span>
                          <span className="cotizador__stepper">
                            <button
                              type="button"
                              className="small"
                              disabled={q === 0}
                              aria-label={`Quitar ${p.name}`}
                              onClick={() => add(p, -step(p))}
                            >
                              −
                            </button>
                            <span className="cotizador__qty">{p.unit === 'Kg' ? `${q} kg` : q}</span>
                            <button type="button" className="small" aria-label={`Agregar ${p.name}`} onClick={() => add(p, step(p))}>
                              +
                            </button>
                          </span>
                        </li>
                      );
                    })}
                  </ul>
                )}
              </section>
            );
          })}

          {items.length > 0 && (
            <section className="card">
              <div className="card__header">
                <strong>Descuento</strong>
              </div>
              <div className="card__body stack">
                {precios.data.promociones.length > 0 && (
                  <div className="actions">
                    <button
                      type="button"
                      className={promocionId === null && !hasManual ? 'small selected' : 'small'}
                      onClick={() => setPromocionId(null)}
                    >
                      Sin descuento
                    </button>
                    {precios.data.promociones.map((p) => (
                      <button
                        key={p.id}
                        type="button"
                        title={p.name}
                        className={promocionId === p.id ? 'small selected' : 'small'}
                        onClick={() => {
                          setPromocionId(promocionId === p.id ? null : p.id);
                          setManual((m) => ({ ...m, value: '' }));
                        }}
                      >
                        {p.label}
                      </button>
                    ))}
                  </div>
                )}
                <div className="actions">
                  <span className="muted">Otro descuento</span>
                  <input
                    type="number"
                    min={0}
                    className="cotizador__manual"
                    value={manual.value}
                    aria-label="Descuento a mano"
                    onChange={(e) => {
                      setManual({ ...manual, value: e.target.value });
                      setPromocionId(null);
                    }}
                  />
                  <div className="segmented">
                    {(['percent', 'amount'] as const).map((k) => (
                      <button
                        key={k}
                        type="button"
                        className={`segmented__option${manual.kind === k ? ' selected' : ''}`}
                        onClick={() => setManual({ ...manual, kind: k })}
                      >
                        {k === 'percent' ? '%' : '$'}
                      </button>
                    ))}
                  </div>
                </div>
              </div>
            </section>
          )}

          <div className="cotizador__bar card">
            {items.length === 0 ? (
              <span className="muted">Agrega prendas con + para cotizar.</span>
            ) : quote.error ? (
              <span className="alert error">{quote.error.message}</span>
            ) : (
              cotizacion && (
                <div className="cotizador__summary">
                  <span className="muted">
                    {cotizacion.garments > 0 && `${cotizacion.garments} ${cotizacion.garments === 1 ? 'prenda' : 'prendas'}`}
                    {cotizacion.discount > 0 &&
                      ` · Subtotal ${price(cotizacion.subtotal)} · ${cotizacion.discountLabel}: -${price(cotizacion.discount)}`}
                  </span>
                  {cotizacion.discountNotApplied && <span className="badge warning">{cotizacion.discountNotApplied}</span>}
                  <strong className="cotizador__total">Total {price(cotizacion.total)}</strong>
                </div>
              )
            )}
            <div className="actions">
              {items.length > 0 && (
                <button type="button" onClick={clear}>
                  Limpiar
                </button>
              )}
              {cotizacion && can('agendar', 'edit') && (
                <Link
                  className="button"
                  to={`/agendar?${new URLSearchParams({
                    ...(cotizacion.garments > 0 ? { prendas: String(Math.round(cotizacion.garments)) } : {}),
                    lineas: cotizacion.lineaServicioIds.join(','),
                  })}`}
                >
                  Agendar
                </Link>
              )}
              <button type="button" className="primary" disabled={!cotizacion || !!quote.error} onClick={copy}>
                Copiar
              </button>
            </div>
          </div>
        </div>
      )}
    </QueryState>
  );
}
