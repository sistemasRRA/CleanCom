import { useQuery } from '@tanstack/react-query';
import { listKey } from './queryKeys';
import { unidadesApi } from './unidadesApi';

/** Active unidades, the same list the Unidades screen shows (it shares the cache). Needs Unidades: View. */
export function useUnidadesActivas() {
  return useQuery({ queryKey: [...listKey, false], queryFn: () => unidadesApi.list({ includeInactive: false }) });
}
