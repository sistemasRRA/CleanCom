import type { Schemas } from '@cleancom/mobile-shared';

/**
 * A forma de pago of the catalog (Operación › Otros catálogos). The ruta brings the active ones in order, so closing a
 * visit or the shift works without signal.
 */
export type FormaPago = Schemas['FormaPagoDto'];

/**
 * What the chofer declares at the end of the shift: every active forma, and one turned off only if a visit recorded it
 * (same lines as the corte de caja the office sees).
 */
export function declarables(formas: FormaPago[], recorded: Schemas['PaymentTotalDto'][]): { id: number; name: string }[] {
  const list = formas.map((f) => ({ id: f.id, name: f.name }));
  for (const r of recorded) {
    if (!list.some((f) => f.id === r.formaPagoId)) list.push({ id: r.formaPagoId, name: r.formaPago });
  }
  return list;
}

/** An amount typed by the chofer ("350.50" or "350,50"), or null when empty or not a number. */
export const parseAmount = (text: string): number | null => {
  const clean = text.trim().replace(/\$|\s/g, '').replace(',', '.');
  if (!clean) return null;
  const n = Number(clean);
  return Number.isFinite(n) && n >= 0 ? n : null;
};

export const money = (n: number) => n.toLocaleString('es-MX', { style: 'currency', currency: 'MXN', maximumFractionDigits: 2 });

export const km = (n: number) => `${n.toLocaleString('es-MX')} km`;
