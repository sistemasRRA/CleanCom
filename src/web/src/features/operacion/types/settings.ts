import type { Schemas } from '../../../shared/api/client';

export type Setting = Schemas['SettingDto'];
export type Ruta = Schemas['RutaDto'];
export type SettingType = Setting['type'];

/**
 * The groups of Operación › Reglas, by the key's prefix ("Agenda.CorteMismoDia" → "Agenda"). Only how the screen
 * groups them: the rules themselves live in the API. A prefix not listed here goes to "Otras".
 */
export const SETTING_GROUPS: { id: string; name: string; description: string; prefixes: string[] }[] = [
  {
    id: 'agenda',
    name: 'Agenda y cortes',
    description: 'Cortes del día, turnos, comida del chofer y paradas fijas.',
    prefixes: ['Agenda', 'Turno', 'Comida', 'Fijas'],
  },
  {
    id: 'rutas',
    name: 'Rutas y tiempos',
    description: 'Base, salida y regreso, cupo, minutos por parada y cómo se calculan los traslados.',
    prefixes: ['Base', 'Ruta', 'Parada'],
  },
  {
    id: 'chofer',
    name: 'Chofer y visitas',
    description: 'Fotos, orden de las visitas, GPS y checklist del turno.',
    prefixes: ['Visita', 'Sucursal', 'Gps', 'Checklist'],
  },
  { id: 'flota', name: 'Flota', description: 'Capacidad y servicio de las unidades y el resumen semanal por correo.', prefixes: ['Unidad', 'Flota'] },
  { id: 'planta', name: 'Planta', description: 'Días de proceso en tienda.', prefixes: ['Planta'] },
  { id: 'crm', name: 'CRM', description: 'Cuándo un invitado es nuevo, está en riesgo o inactivo y cuándo volver a llamar.', prefixes: ['Crm'] },
  { id: 'promociones', name: 'Promociones', description: 'Metas de canje y tope de sellos.', prefixes: ['Promociones'] },
  {
    id: 'invitado',
    name: 'App del invitado y acceso',
    description: 'Códigos, PIN, sesión, contraseñas de oficina, invitación y nota de cotización.',
    prefixes: ['AppInvitado', 'Acceso', 'Cotizacion'],
  },
  { id: 'correo', name: 'Correo', description: 'Pie de los correos que manda el sistema.', prefixes: ['Correo'] },
];

const OTHER = { id: 'otras', name: 'Otras', description: '', prefixes: [] as string[] };

export function groupOf(key: string) {
  const prefix = key.split('.')[0];
  return SETTING_GROUPS.find((g) => g.prefixes.includes(prefix)) ?? OTHER;
}

/** The settings in their groups, in the order of SETTING_GROUPS (and of the API inside each). */
export function groupSettings(settings: Setting[]) {
  const groups = [...SETTING_GROUPS, OTHER].map((g) => ({ ...g, settings: [] as Setting[] }));
  for (const s of settings) groups.find((g) => g.id === groupOf(s.key).id)!.settings.push(s);
  return groups.filter((g) => g.settings.length > 0);
}

/** Lowercase without accents, so "codigo" finds "Código". */
export const normalize = (text: string) =>
  text
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase();

export function matches(s: Setting, search: string) {
  const q = normalize(search.trim());
  if (!q) return true;
  return [s.description, s.key, s.value, groupOf(s.key).name].some((t) => normalize(t).includes(q));
}

const numberFormat = new Intl.NumberFormat('es-MX', { maximumFractionDigits: 4 });

export function displayValue(type: SettingType, value: string) {
  if (type === 'Boolean') return value === 'true' ? 'Sí' : 'No';
  if ((type === 'Integer' || type === 'Decimal') && value.trim() !== '' && !Number.isNaN(Number(value))) return numberFormat.format(Number(value));
  if (type === 'TimeRange') return value.replace('-', ' a ');
  if (type === 'EmailList') return emailList(value).join(', ') || 'Nadie';
  if (type === 'Text' && value.trim() === '') return 'Vacío';
  return value;
}

export const emailList = (value: string) =>
  value
    .split(/[,;\s]+/)
    .map((e) => e.trim())
    .filter(Boolean);

/** The rules a ruta can change for itself (Operación › Rutas), and the ruta's field that holds its own value. */
const PER_RUTA: Record<string, 'cupoParadas' | 'recoleccionGoal' | 'maxReturnTime' | 'maxReturnTimeSaturday'> = {
  'Ruta.CupoParadas': 'cupoParadas',
  'Ruta.MetaRecolecciones': 'recoleccionGoal',
  'Ruta.RegresoMaximo': 'maxReturnTime',
  'Ruta.RegresoMaximoSabado': 'maxReturnTimeSaturday',
};

/** Each active ruta with its own value of the rule ("16", "17:30"), or null when it uses the general one. */
export function rutaValues(key: string, rutas: Ruta[]) {
  const field = PER_RUTA[key];
  return rutas
    .filter((r) => r.active)
    .map((r) => {
      const own = field ? r[field] : null;
      return { ruta: r, value: own == null ? null : typeof own === 'string' ? own.slice(0, 5) : String(own) };
    });
}
