import { price } from '../../../shared/utils/format';
import { UNIT, type Precio } from '../types/precios';

/** Pieces or kilos chosen of each price, by its id. */
export type Quantities = Record<number, number>;

/** One piece at a time; half a kilo at a time. */
export const stepOf = (p: Precio) => (p.unit === 'Kg' ? 0.5 : 1);

export function addQuantity(quantities: Quantities, p: Precio, by: number): Quantities {
  return { ...quantities, [p.id]: Math.max(0, Math.round(((quantities[p.id] ?? 0) + by) * 100) / 100) };
}

/** The chosen ones, as the API takes them (POST /precios/cotizar and /agenda/agendar). */
export function chosenItems(quantities: Quantities) {
  return Object.entries(quantities)
    .filter(([, q]) => q > 0)
    .map(([id, quantity]) => ({ precioId: Number(id), quantity }));
}

/** "12:2,15:3.5" in a link, and back. */
export const itemsParam = (quantities: Quantities) =>
  chosenItems(quantities)
    .map((i) => `${i.precioId}:${i.quantity}`)
    .join(',');
export function parseItems(param: string | null): Quantities {
  const result: Quantities = {};
  for (const pair of (param ?? '').split(',')) {
    const [id, quantity] = pair.split(':').map(Number);
    if (Number.isInteger(id) && id > 0 && quantity > 0) result[id] = quantity;
  }
  return result;
}

/** The prices of a group with − and + (Responder rápido and Agendar). */
export function PrendaList({ items, quantities, onAdd }: { items: Precio[]; quantities: Quantities; onAdd: (p: Precio, by: number) => void }) {
  return (
    <ul className="prenda-list">
      {items.map((p) => {
        const q = quantities[p.id] ?? 0;
        return (
          <li key={p.id} className={q > 0 ? 'chosen' : undefined}>
            <span>{p.name}</span>
            <span className="muted">
              {price(p.amount)} / {UNIT[p.unit]}
            </span>
            <span className="prenda-list__stepper">
              <button type="button" className="small" disabled={q === 0} aria-label={`Quitar ${p.name}`} onClick={() => onAdd(p, -stepOf(p))}>
                −
              </button>
              <span className="prenda-list__qty">{p.unit === 'Kg' ? `${q} kg` : q}</span>
              <button type="button" className="small" aria-label={`Agregar ${p.name}`} onClick={() => onAdd(p, stepOf(p))}>
                +
              </button>
            </span>
          </li>
        );
      })}
    </ul>
  );
}
