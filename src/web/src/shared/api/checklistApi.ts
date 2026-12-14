import { api, unwrap } from './client';

/** The photos of the shift checklists (Evidencias y caja and Unidades): the screens never call `api` directly. */
export const checklistFilesApi = {
  /** GET /checklist/fotos/{id} */
  photo: (id: number) => unwrap(api.GET('/checklist/fotos/{id}', { params: { path: { id } }, parseAs: 'blob' })),
};
