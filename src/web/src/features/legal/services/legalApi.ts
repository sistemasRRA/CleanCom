import { api, unwrap } from '../../../shared/api/client';
import type { Body } from '../../../shared/api/types';

/** Calls to the API of the legal documents: the screens never call `api` directly. */
export const legalApi = {
  /** GET /legal/{slug}: current version, public (no session). */
  current: (slug: string) => unwrap(api.GET('/legal/{slug}', { params: { path: { slug } } })),
  /** GET /legal: every version, newest first. */
  list: () => unwrap(api.GET('/legal')),
  /** POST /legal: publishes a new version. */
  publish: (body: Body<'/legal', 'post'>) => unwrap(api.POST('/legal', { body })),
};
