import { api, unwrap } from './client';

/** The photos of the handoffs at a sucursal (ficha del pedido): the screens never call `api` directly. */
export const sucursalFilesApi = {
  /** GET /sucursal/fotos/{id} */
  photo: (id: number) => unwrap(api.GET('/sucursal/fotos/{id}', { params: { path: { id } }, parseAs: 'blob' })),
};
