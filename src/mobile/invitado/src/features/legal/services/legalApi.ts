import { api, unwrap, type ApiBody } from '@cleancom/mobile-shared';

/** Calls to the API of the legal documents: the screens never call `api` directly. */
export const legalApi = {
  /** GET /legal/{slug}: current version; works without session (before signing in). */
  current: (slug: string) => unwrap(api.GET('/legal/{slug}', { params: { path: { slug } } })),
  /** GET /yo/legal: what I still have to accept. */
  pending: () => unwrap(api.GET('/yo/legal')),
  /** POST /yo/legal/aceptar: returns what is still pending. */
  accept: (body: ApiBody<'/yo/legal/aceptar', 'post'>) => unwrap(api.POST('/yo/legal/aceptar', { body })),
};
