import { lazy } from 'react';
import './avisos.css';
// Public API of the avisos feature: other features and the app import only from here.
export { AvisosOficinaBell, openAvisosOficina } from './components/AvisosOficinaBell';
export { SendByHand } from './components/SendByHand';
export { avisosKey } from './services/queryKeys';
export { AVISO_STATE, CANAL } from './types/avisos';
export { avisosApi } from './services/avisosApi';

/**
 * Loaded when opened: the menu loads this feature for the bell, and the screen would bring KPIs (Metas) with it to
 * every first load.
 */
export const WhatsAppYMetas = lazy(() => import('./pages/WhatsAppYMetas').then((m) => ({ default: m.WhatsAppYMetas })));
