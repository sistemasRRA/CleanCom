import { api, unwrap } from './client';

/** The catalog of formas de pago (Operación › Otros catálogos), read by every screen that shows or captures a payment. */
export const formasPagoApi = {
  /** GET /formas-pago: in their order; only the active ones to capture a payment, all of them to filter. */
  list: (activas: boolean) => unwrap(api.GET('/formas-pago', { params: { query: { activas } } })),
};
