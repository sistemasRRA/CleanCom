import { api, unwrap } from '../../../shared/api/client';
import type { Body, Query } from '../../../shared/api/types';

/** Calls to the API of avisos: the screens never call `api` directly. */
export const avisosApi = {
  /** GET /avisos */
  list: (query: Query<'/avisos', 'get'>) => unwrap(api.GET('/avisos', { params: { query } })),
  /** GET /avisos-oficina */
  listOficina: () => unwrap(api.GET('/avisos-oficina')),
  /** POST /avisos-oficina/{id}/atendido */
  attendOficina: (id: number) => unwrap(api.POST('/avisos-oficina/{id}/atendido', { params: { path: { id } } })),
  /** POST /avisos-oficina/atendidos (up to 100 per call: more go in several) */
  attendManyOficina: async (ids: number[]) => {
    let last;
    for (let i = 0; i < ids.length; i += 100) {
      last = await unwrap(api.POST('/avisos-oficina/atendidos', { body: { ids: ids.slice(i, i + 100) } }));
    }
    return last;
  },
  /** POST /avisos/{id}/mandado */
  markSentByHand: (id: number) => unwrap(api.POST('/avisos/{id}/mandado', { params: { path: { id } } })),
  /** GET /plantillas */
  listPlantillas: () => unwrap(api.GET('/plantillas')),
  /** PUT /plantillas/{id} */
  updatePlantilla: (id: number, body: Body<'/plantillas/{id}', 'put'>) => unwrap(api.PUT('/plantillas/{id}', { params: { path: { id } }, body })),
  /** POST /plantillas/{id}/previsualizar */
  previewPlantilla: (id: number, body: Body<'/plantillas/{id}/previsualizar', 'post'>) =>
    unwrap(api.POST('/plantillas/{id}/previsualizar', { params: { path: { id } }, body })),
};
