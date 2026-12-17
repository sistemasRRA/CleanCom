import { api, unwrap, type ApiBody } from '@cleancom/mobile-shared';

/** Calls to the API of the push notices: the screens never call `api` directly. */
export const avisosApi = {
  /** POST /yo/dispositivos: this phone receives my notices by push (sent on every start with a session). */
  registerDevice: (body: ApiBody<'/yo/dispositivos', 'post'>) => unwrap(api.POST('/yo/dispositivos', { body })),
  /** POST /yo/dispositivos/quitar: signing out, this phone stops receiving my notices. */
  removeDevice: (body: ApiBody<'/yo/dispositivos/quitar', 'post'>) => unwrap(api.POST('/yo/dispositivos/quitar', { body })),
};
