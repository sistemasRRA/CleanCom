/**
 * Office web screens. Keys are the ones in `Screens` (CleanCom.Domain); the menu only shows
 * the screens the user can view. Names, descriptions and paths are what the user sees, so they are in Spanish.
 * `week` is when the screen gets built according to docs/05-plan-de-trabajo.md; no week = available.
 */
export type MenuScreen = {
  key: string;
  name: string;
  path: string;
  group: string;
  /** What the screen is for, in a line: the menu's tooltip. */
  description: string;
  week?: number;
};

export const SCREENS: MenuScreen[] = [
  { key: 'panel-del-dia', name: 'Panel del día', path: '/panel-del-dia', group: 'Operación diaria', description: 'Cómo va el día en vivo: rutas, atrasos y pendientes.' },
  { key: 'agendar', name: 'Agendar', path: '/agendar', group: 'Operación diaria', description: 'Recolecciones y entregas con el cupo de cada ruta.' },
  { key: 'rutas', name: 'Rutas', path: '/rutas', group: 'Operación diaria', description: 'Paradas, orden, chofer y unidad de cada ruta del día.' },
  { key: 'paradas-fijas', name: 'Paradas fijas', path: '/paradas-fijas', group: 'Operación diaria', description: 'Convenios, insumos y traspasos que se repiten cada semana.' },
  { key: 'pedidos', name: 'Pedidos', path: '/pedidos', group: 'Operación diaria', description: 'Cada pedido por etapa, de la recolección a la entrega.' },
  { key: 'tickets-en-planta', name: 'Tickets en planta', path: '/tickets-en-planta', group: 'Operación diaria', description: 'Tickets del punto de venta y prendas listas.' },
  { key: 'vista-del-chofer', name: 'Vista del chofer', path: '/vista-del-chofer', group: 'Operación diaria', description: 'La ruta del día como la ve el chofer en su app.' },
  { key: 'responder-rapido', name: 'Responder rápido', path: '/responder-rapido', group: 'Operación diaria', description: '¿Llegamos a una colonia?, precios y cotización para el invitado.' },
  { key: 'clientes-crm', name: 'Clientes (CRM)', path: '/clientes', group: 'Clientes', description: 'Estatus de cada invitado y a quién llamar hoy.' },
  { key: 'promociones', name: 'Promociones', path: '/promociones', group: 'Clientes', description: 'Cuponera, sellos y beneficios de los invitados.' },
  { key: 'whatsapp-y-metas', name: 'WhatsApp y metas', path: '/whatsapp-y-metas', group: 'Clientes', description: 'Avisos a los invitados, plantillas y metas.' },
  { key: 'clientes-y-fuentes', name: 'Clientes y fuentes', path: '/clientes-y-fuentes', group: 'Gerencia', description: 'Clientes nuevos, recurrentes y perdidos por fuente.' },
  { key: 'kpis', name: 'KPIs', path: '/kpis', group: 'Gerencia', description: 'Indicadores contra su meta, por semana, mes y ruta.' },
  { key: 'evidencias-y-caja', name: 'Evidencias y caja', path: '/evidencias-y-caja', group: 'Gerencia', description: 'Fotos, firmas y el corte de caja de cada turno.' },
  { key: 'unidades', name: 'Unidades', path: '/unidades', group: 'Administración', description: 'Flota: documentos, servicios, pagos y fallas.' },
  { key: 'operacion', name: 'Operación', path: '/operacion', group: 'Administración', description: 'Reglas de agenda y ruteo, rutas, zonas, lugares y cobertura.' },
  { key: 'precios', name: 'Precios', path: '/precios', group: 'Administración', description: 'Lista de precios por grupo y nota de las cotizaciones.' },
  { key: 'usuarios', name: 'Usuarios', path: '/usuarios', group: 'Administración', description: 'Usuarios de oficina y choferes, y bitácora de cambios.' },
  { key: 'roles-y-permisos', name: 'Roles y permisos', path: '/roles-y-permisos', group: 'Administración', description: 'Qué pantallas ve y edita cada rol.' },
];
