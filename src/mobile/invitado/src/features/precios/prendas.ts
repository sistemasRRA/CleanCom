import type { Schemas } from '@cleancom/mobile-shared';
import { useEffect, useState } from 'react';
import { preciosApi } from './services/preciosApi';

export type Precio = Schemas['PrecioDto'];
export type Cotizacion = Schemas['CotizacionDto'];

/** Pieces or kilos chosen of each price, by its id. */
export type Quantities = Record<number, number>;

export const UNIT: Record<Schemas['PrecioUnit'], string> = { Pieza: 'pieza', Kg: 'kg' };

/** One piece at a time; half a kilo at a time. */
export const stepOf = (p: Precio) => (p.unit === 'Kg' ? 0.5 : 1);

export const price = (n: number) =>
  n.toLocaleString('es-MX', { style: 'currency', currency: 'MXN', minimumFractionDigits: Number.isInteger(n) ? 0 : 2, maximumFractionDigits: 2 });

export function addQuantity(quantities: Quantities, p: Precio, by: number): Quantities {
  return { ...quantities, [p.id]: Math.max(0, Math.round(((quantities[p.id] ?? 0) + by) * 100) / 100) };
}

/** The chosen ones, as the API takes them (POST /precios/cotizar and /agenda/agendar). */
export function chosenItems(quantities: Quantities) {
  return Object.entries(quantities)
    .filter(([, q]) => q > 0)
    .map(([id, quantity]) => ({ precioId: Number(id), quantity }));
}

/** "12:2,15:3.5" to open Pedir with them, and back. */
export const itemsParam = (quantities: Quantities) =>
  chosenItems(quantities)
    .map((i) => `${i.precioId}:${i.quantity}`)
    .join(',');
export function parseItems(param: string | undefined): Quantities {
  const result: Quantities = {};
  for (const pair of (param ?? '').split(',')) {
    const [id, quantity] = pair.split(':').map(Number);
    if (Number.isInteger(id) && id > 0 && quantity > 0) result[id] = quantity;
  }
  return result;
}

/** What the chosen prendas cost, added up by the API on every change (same rules as the office). */
export function useEstimate(quantities: Quantities) {
  const [quoted, setQuoted] = useState<Cotizacion | null>(null);
  const [error, setError] = useState<string | null>(null);
  const items = chosenItems(quantities);
  const key = JSON.stringify(items);

  useEffect(() => {
    const list = JSON.parse(key) as { precioId: number; quantity: number }[];
    if (list.length === 0) return;
    let cancelled = false;
    preciosApi
      .quote({ items: list, promocionId: null, discountPercent: null, discountAmount: null })
      .then((c) => {
        if (cancelled) return;
        setQuoted(c);
        setError(null);
      })
      .catch((e: Error) => !cancelled && setError(e.message));
    return () => {
      cancelled = true;
    };
  }, [key]);

  // With nothing chosen there is no estimate, even if the last answer is still kept.
  return { items, cotizacion: items.length > 0 ? quoted : null, error: items.length > 0 ? error : null };
}
