import { api, unwrap } from '../../../shared/api/client';

/** Calls to the API of Responder rápido: the screens never call `api` directly. */
export const responderApi = {
  /** GET /responder/llegamos?q=: whether a CP or colonia is covered and when the next visit is. */
  llegamos: (q: string) => unwrap(api.GET('/responder/llegamos', { params: { query: { q } } })),
};
