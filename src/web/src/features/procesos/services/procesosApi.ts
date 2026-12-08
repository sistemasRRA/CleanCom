import { api, unwrap } from '../../../shared/api/client';

/** Calls to the API of Usuarios › Procesos (SuperUser and Administración): the screens never call `api` directly. */
export const procesosApi = {
  /** GET /procesos */
  list: () => unwrap(api.GET('/procesos')),
  /** POST /procesos/{id}/ejecutar */
  run: (id: string) => unwrap(api.POST('/procesos/{id}/ejecutar', { params: { path: { id } } })),
  /** POST /procesos/panel: a one-minute link to the Hangfire dashboard, relative to the API's address. */
  panel: () => unwrap(api.POST('/procesos/panel')),
};
