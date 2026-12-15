import type { Schemas } from '../../../shared/api/client';

export type Precios = Schemas['PreciosDto'];
export type PrecioGroup = Schemas['PrecioGroupDto'];
export type Precio = Schemas['PrecioDto'];
export type PrecioUnit = Schemas['PrecioUnit'];
export type CotizacionPromocion = Schemas['CotizacionPromocionDto'];
export type Cotizacion = Schemas['CotizacionDto'];
export type CotizarRequest = Schemas['CotizarRequest'];

export const UNIT: Record<PrecioUnit, string> = { Pieza: 'pieza', Kg: 'kg' };
