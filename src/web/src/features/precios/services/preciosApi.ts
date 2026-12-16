import { api, unwrap } from '../../../shared/api/client';
import type { Body } from '../../../shared/api/types';

/** Calls to the API of precios: the screens never call `api` directly. */
export const preciosApi = {
  /** GET /precios: groups, note of the cotizaciones and the promociones that can be quoted. */
  list: () => unwrap(api.GET('/precios')),
  /** PUT /precios */
  save: (body: Body<'/precios', 'put'>) => unwrap(api.PUT('/precios', { body })),
  /** POST /precios/restaurar: back to the original list. */
  restore: () => unwrap(api.POST('/precios/restaurar')),
  /** POST /precios/cotizar */
  quote: (body: Body<'/precios/cotizar', 'post'>) => unwrap(api.POST('/precios/cotizar', { body })),
};
