import type { Schemas } from '../../../shared/api/client';

export type Llegamos = Schemas['LlegamosDto'];
export type LlegamosResult = Schemas['LlegamosResultDto'];

export type ResponderTab = 'llegamos' | 'precios';

export const TABS: { key: ResponderTab; name: string }[] = [
  { key: 'llegamos', name: '¿Llegamos?' },
  { key: 'precios', name: 'Precios y cotización' },
];
