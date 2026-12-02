import { api, unwrap } from '../../../shared/api/client';
import type { Body } from '../../../shared/api/types';

/** Calls to the API of Mi perfil: the screens never call `api` directly. */
export const perfilApi = {
  /** GET /perfil */
  get: () => unwrap(api.GET('/perfil')),
  /** PUT /perfil */
  update: (body: Body<'/perfil', 'put'>) => unwrap(api.PUT('/perfil', { body })),
  /** POST /perfil/foto (multipart: the generated type does not describe the file, so the caller builds the form data). */
  setPhoto: (data: FormData) => unwrap(api.POST('/perfil/foto', { body: {} as never, bodySerializer: () => data })),
  /** DELETE /perfil/foto */
  removePhoto: () => unwrap(api.DELETE('/perfil/foto')),
};
