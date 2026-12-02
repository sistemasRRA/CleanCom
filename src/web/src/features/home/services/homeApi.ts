import { api, unwrap } from '../../../shared/api/client';
import { keys } from '../../../shared/api/queryKeys';

/** Calls to the API of the home: the screens never call `api` directly. */
export const homeApi = {
  /** GET /inicio */
  get: () => unwrap(api.GET('/inicio')),
};

export const inicioKey = keys.inicio;
