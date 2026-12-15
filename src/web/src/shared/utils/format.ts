/** Empty text to null, for optional fields. */
export function optional(text: string) {
  return text.trim() === '' ? null : text.trim();
}

export function optionalNumber(text: string) {
  return text.trim() === '' ? null : Number(text);
}

/** Pesos without cents: "$1,250". */
export const money = (n?: number | null) =>
  n == null ? '—' : n.toLocaleString('es-MX', { style: 'currency', currency: 'MXN', maximumFractionDigits: 0 });

/** Escapes text to put it inside HTML (map popups). */
export const escapeHtml = (s: string) => s.replace(/[&<>"']/g, (c) => `&#${c.charCodeAt(0)};`);

/** A price: cents only when it has them ("$89", "$241.50"). */
export const price = (n?: number | null) =>
  n == null
    ? '—'
    : n.toLocaleString('es-MX', { style: 'currency', currency: 'MXN', minimumFractionDigits: Number.isInteger(n) ? 0 : 2, maximumFractionDigits: 2 });

/** Copies text to the clipboard; false when the browser does not allow it. */
export async function copyText(text: string) {
  try {
    await navigator.clipboard.writeText(text);
    return true;
  } catch {
    return false;
  }
}
