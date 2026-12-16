import { api, unwrap, type ApiBody } from '@cleancom/mobile-shared';

/** Calls to the API of precios: the screens never call `api` directly. */
export const preciosApi = {
  /** GET /precios: for the invitado, the groups with prices and the note (no promociones). */
  list: () => unwrap(api.GET('/precios')),
  /** POST /precios/cotizar (without discounts: those are applied when the pedido is received). */
  quote: (body: ApiBody<'/precios/cotizar', 'post'>) => unwrap(api.POST('/precios/cotizar', { body })),
};
