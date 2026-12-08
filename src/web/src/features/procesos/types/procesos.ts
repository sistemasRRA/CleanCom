import type { Schemas } from '../../../shared/api/client';

export type Proceso = Schemas['ProcesoDto'];

/** Badge color by Hangfire state of the last run. */
export const STATE_BADGE: Record<string, string> = {
  Succeeded: 'success',
  Failed: 'danger',
  Scheduled: 'warning',
  Processing: 'brand',
  Enqueued: 'brand',
};
