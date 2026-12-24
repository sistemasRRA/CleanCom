/** Shared TanStack Query keys, so everything that depends on a catalog can be refetched. */
export const keys = {
  settings: ['settings'] as const,
  settingHistory: (key: string) => ['settings', 'history', key] as const,
  rutas: ['rutas'] as const,
  zonas: ['zonas'] as const,
  lugares: ['lugares'] as const,
  nonWorkingDays: ['non-working-days'] as const,
  coverage: ['coverage'] as const,
  reasons: ['reasons'] as const,
  paradaTypes: ['parada-types'] as const,
  /** Points of the chofer's shift checklist (Operación › Checklist del chofer). */
  checklistItems: ['checklist-items'] as const,
  lineasServicio: ['lineas-servicio'] as const,
  /** Formas de pago, by activas (true/false); the prefix refetches both. */
  formasPago: ['formas-pago'] as const,
  pedidos: ['pedidos'] as const,
  agendaBoard: ['agenda', 'tablero'] as const,
  crm: ['crm'] as const,
  paradasFijas: ['paradas-fijas'] as const,
  rutasDia: ['rutas', 'dia'] as const,
  planta: ['planta'] as const,
  postalCodes: ['postal-codes'] as const,
  users: ['users'] as const,
  operadores: ['operadores'] as const,
  roles: ['roles'] as const,
  assignableRoles: ['users', 'roles'] as const,
  screens: ['roles', 'screens'] as const,
  me: ['me'] as const,
  /** Mi perfil's data. */
  profile: ['perfil'] as const,
  /** The signed-in user's photo, by version: a new photo is a new key. */
  profilePhoto: (version: string | null) => ['perfil', 'foto', version] as const,
  userPhoto: (id: number, version: string | null) => ['users', id, 'foto', version] as const,
  /** The office home's numbers (GET /inicio). */
  inicio: ['inicio'] as const,
  /** The nightly jobs of Usuarios › Procesos. */
  procesos: ['procesos'] as const,
  /** The price list (Precios, Responder rápido). */
  precios: ['precios'] as const,
  /** Versions of the aviso de privacidad and the términos y condiciones (Operación). */
  legal: ['legal'] as const,
};
