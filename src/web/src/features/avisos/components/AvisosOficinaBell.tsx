import { type ReactNode, useEffect, useMemo, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { createPortal } from 'react-dom';
import { Link } from 'react-router';
import { type Schemas } from '../../../shared/api/client';
import { keys } from '../../../shared/api/queryKeys';
import { useSession } from '../../../shared/session/Session';
import { useSave } from '../../../shared/hooks/useSave';
import { Dialog } from '../../../shared/components/Dialog';
import { addDays, todayInMexicoCity } from '../../../shared/utils/dates';
import { avisosApi } from '../services/avisosApi';
import type { AvisoOficina } from '../types/avisos';

export const avisosOficinaKey = ['avisos-oficina'] as const;

const OPEN_EVENT = 'cleancom:abrir-avisos-oficina';

/** Opens the bell's dialog from elsewhere (the home's "Avisos"). */
export function openAvisosOficina() {
  window.dispatchEvent(new Event(OPEN_EVENT));
}

type Kind = Schemas['AvisoOficinaKind'];
type Group = 'invitados' | 'flota' | 'turnos' | 'rutas';

/** Name, group of the filter and color of each kind. */
const KIND: Record<Kind, { name: string; group: Group; tone: 'success' | 'brand' | 'warning' | 'danger' }> = {
  NuevoPedido: { name: 'Pedido nuevo', group: 'invitados', tone: 'success' },
  CambioDeDia: { name: 'Cambio de día', group: 'invitados', tone: 'brand' },
  Cancelacion: { name: 'Cancelación', group: 'invitados', tone: 'danger' },
  FallaUnidad: { name: 'Falla de unidad', group: 'flota', tone: 'danger' },
  VencimientoUnidad: { name: 'Vencimiento de unidad', group: 'flota', tone: 'warning' },
  ChecklistTurno: { name: 'Checklist de turno', group: 'turnos', tone: 'warning' },
  RutaOptimizada: { name: 'Ruta optimizada', group: 'rutas', tone: 'success' },
  RutaPorRevisar: { name: 'Ruta por revisar', group: 'rutas', tone: 'warning' },
  OrdenSugerido: { name: 'Orden sugerido', group: 'rutas', tone: 'brand' },
  PrendasDiferentes: { name: 'Prendas distintas', group: 'invitados', tone: 'warning' },
  CobroDiferente: { name: 'Cobro distinto', group: 'invitados', tone: 'warning' },
};

const GROUPS: { key: Group; name: string }[] = [
  { key: 'invitados', name: 'Invitados' },
  { key: 'flota', name: 'Flota' },
  { key: 'turnos', name: 'Turnos' },
  { key: 'rutas', name: 'Rutas' },
];

const dayKey = new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Mexico_City' });
const dayName = new Intl.DateTimeFormat('es-MX', { weekday: 'long', day: 'numeric', month: 'long', timeZone: 'America/Mexico_City' });
const timeOf = new Intl.DateTimeFormat('es-MX', { hour: 'numeric', minute: '2-digit', timeZone: 'America/Mexico_City' });

/** "Hoy", "Ayer" or "lunes 14 de diciembre", in Mexico City time. */
function dayLabel(iso: string) {
  const day = dayKey.format(new Date(iso));
  const today = todayInMexicoCity();
  if (day === today) return 'Hoy';
  if (day === addDays(today, -1)) return 'Ayer';
  const text = dayName.format(new Date(iso));
  return text.charAt(0).toUpperCase() + text.slice(1);
}

const time = (iso: string) => timeOf.format(new Date(iso));

function Svg({ children, size = 18 }: { children: ReactNode; size?: number }) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 24 24"
      aria-hidden="true"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      {children}
    </svg>
  );
}

function BellIcon() {
  return (
    <Svg>
      <path d="M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9" />
      <path d="M10.3 21a1.94 1.94 0 0 0 3.4 0" />
    </Svg>
  );
}

const CheckIcon = () => (
  <Svg size={14}>
    <path d="M20 6 9 17l-5-5" />
  </Svg>
);

/** An icon by kind, so the list reads at a glance. */
function KindIcon({ kind }: { kind: Kind }) {
  switch (kind) {
    case 'NuevoPedido':
      return (
        <Svg>
          <path d="M12 5v14M5 12h14" />
        </Svg>
      );
    case 'CambioDeDia':
      return (
        <Svg>
          <rect x="3" y="4" width="18" height="18" rx="2" />
          <path d="M16 2v4M8 2v4M3 10h18" />
        </Svg>
      );
    case 'Cancelacion':
      return (
        <Svg>
          <circle cx="12" cy="12" r="9" />
          <path d="m15 9-6 6M9 9l6 6" />
        </Svg>
      );
    case 'FallaUnidad':
      return (
        <Svg>
          <path d="M10.3 3.9 1.8 18a2 2 0 0 0 1.7 3h17a2 2 0 0 0 1.7-3L13.7 3.9a2 2 0 0 0-3.4 0Z" />
          <path d="M12 9v4M12 17h.01" />
        </Svg>
      );
    case 'VencimientoUnidad':
      return (
        <Svg>
          <circle cx="12" cy="12" r="9" />
          <path d="M12 7v5l3 2" />
        </Svg>
      );
    case 'ChecklistTurno':
      return (
        <Svg>
          <rect x="5" y="3" width="14" height="18" rx="2" />
          <path d="m9 12 2 2 4-4M9 17h6" />
        </Svg>
      );
    case 'PrendasDiferentes':
      // A hanger: what the chofer received differs from what the invitado chose.
      return (
        <Svg>
          <path d="M12 7a2 2 0 1 1 2-2M12 7v2l-9 7h18l-9-7" />
        </Svg>
      );
    case 'CobroDiferente':
      // A bill: the chofer charged a different amount from the price list.
      return (
        <Svg>
          <rect x="3" y="6" width="18" height="12" rx="2" />
          <circle cx="12" cy="12" r="2.5" />
        </Svg>
      );
    case 'RutaOptimizada':
    case 'RutaPorRevisar':
    case 'OrdenSugerido':
      return (
        <Svg>
          <circle cx="6" cy="19" r="2" />
          <circle cx="18" cy="5" r="2" />
          <path d="M8 19h8.5a3.5 3.5 0 0 0 0-7h-9a3.5 3.5 0 0 1 0-7H16" />
        </Svg>
      );
  }
}

/**
 * The office bell (menu): what the invitado did in the app (new pedido, day change, cancellation), the fallas the
 * chofer reported from the app, the unidades' dates that notify today (seguro, verificación, payments, service) and
 * the shift checklists that are missing and the automatic optimization of the rutas, so the office sees it without opening each pedido or unidad. Anyone marks
 * one, or all, as attended for everyone. Reloads every minute.
 */
export function AvisosOficinaBell() {
  const { can } = useSession();
  // Invitado notices for Agendar, Pedidos or CRM; flota (fallas and dates) for Unidades, Rutas or Panel del día.
  const allowed = can('agendar') || can('pedidos') || can('clientes-crm') || can('unidades') || can('rutas') || can('panel-del-dia');
  const [open, setOpen] = useState(false);
  useEffect(() => {
    const show = () => setOpen(true);
    window.addEventListener(OPEN_EVENT, show);
    return () => window.removeEventListener(OPEN_EVENT, show);
  }, []);
  const avisos = useQuery({
    queryKey: avisosOficinaKey,
    queryFn: () => avisosApi.listOficina(),
    enabled: allowed,
    refetchInterval: 60_000,
  });
  if (!allowed) return null;
  const pending = avisos.data?.pending ?? 0;
  const label = pending > 0 ? `Avisos (${pending} sin atender)` : 'Avisos';

  return (
    <>
      <button type="button" className="menu__theme menu__bell" onClick={() => setOpen(true)} aria-label={label} data-tooltip={label}>
        <BellIcon />
        <span className="menu__theme-label">Avisos</span>
        {pending > 0 && <span className="menu__bell-count">{pending > 99 ? '99+' : pending}</span>}
      </button>
      {/* Outside the menu, so the menu styles do not reach its buttons. */}
      {open && createPortal(<AvisosOficinaDialog data={avisos.data} onClose={() => setOpen(false)} />, document.body)}
    </>
  );
}

function AvisosOficinaDialog({ data, onClose }: { data?: Schemas['AvisosOficinaDto']; onClose: () => void }) {
  const [view, setView] = useState<'pending' | 'attended'>('pending');
  const [group, setGroup] = useState<Group | 'all'>('all');
  // The home counts the same notices.
  const refetch = [avisosOficinaKey, keys.inicio];
  const attend = useSave((id: number) => avisosApi.attendOficina(id), { refetch });
  const attendAll = useSave((ids: number[]) => avisosApi.attendManyOficina(ids), { refetch, message: 'Avisos marcados como atendidos.' });

  const all = data?.avisos ?? [];
  const inView = all.filter((a) => (view === 'pending') === !a.attendedAt);
  const counts = useMemo(() => {
    const c: Record<Group, number> = { invitados: 0, flota: 0, turnos: 0, rutas: 0 };
    for (const a of inView) c[KIND[a.kind].group]++;
    return c;
  }, [inView]);
  // Only the groups that have notices; with one alone the filter says nothing.
  const groups = GROUPS.filter((g) => counts[g.key] > 0);
  const shown = group === 'all' ? inView : inView.filter((a) => KIND[a.kind].group === group);
  const pendingCount = data?.pending ?? 0;

  // Newest first, under a header per day.
  const days: { label: string; avisos: AvisoOficina[] }[] = [];
  for (const a of shown) {
    const label = dayLabel(a.createdAt);
    const last = days[days.length - 1];
    if (last?.label === label) last.avisos.push(a);
    else days.push({ label, avisos: [a] });
  }

  function choose(v: 'pending' | 'attended') {
    setView(v);
    setGroup('all');
  }

  return (
    <Dialog
      title="Avisos"
      onClose={onClose}
      onSubmit={onClose}
      submitText="Cerrar"
      hideCancel
      className="avisos-dialog"
      error={attend.error ?? attendAll.error}
    >
      <div className="avisos__toolbar">
        <div className="segmented" role="group" aria-label="Avisos">
          <button type="button" className={`segmented__option${view === 'pending' ? ' selected' : ''}`} onClick={() => choose('pending')}>
            Sin atender{pendingCount > 0 && <span className="avisos__count">{pendingCount}</span>}
          </button>
          <button type="button" className={`segmented__option${view === 'attended' ? ' selected' : ''}`} onClick={() => choose('attended')}>
            Atendidos
          </button>
        </div>
        {view === 'pending' && shown.length > 1 && (
          <button
            type="button"
            className="small"
            disabled={attendAll.isPending}
            onClick={() => attendAll.mutate(shown.map((a) => a.id))}
          >
            <CheckIcon /> {group === 'all' ? 'Marcar todos como atendidos' : `Marcar ${shown.length} como atendidos`}
          </button>
        )}
      </div>

      {groups.length > 1 && (
        <div className="avisos__filters" role="group" aria-label="Tipo de aviso">
          <button type="button" className={`avisos__chip${group === 'all' ? ' selected' : ''}`} onClick={() => setGroup('all')}>
            Todos <span>{inView.length}</span>
          </button>
          {groups.map((g) => (
            <button
              key={g.key}
              type="button"
              className={`avisos__chip${group === g.key ? ' selected' : ''}`}
              onClick={() => setGroup(g.key)}
            >
              {g.name} <span>{counts[g.key]}</span>
            </button>
          ))}
        </div>
      )}

      {shown.length === 0 ? (
        <div className="avisos__empty">
          {view === 'pending' ? (
            <>
              <strong>Todo al día</strong>
              <span className="muted">
                No hay avisos sin atender. Aquí llega lo que los invitados hacen en la app (pedidos nuevos, cambios de día y cancelaciones),
                las fallas que reportan los choferes, los vencimientos, pagos y servicios de las unidades, los checklists de turno que
                faltan y la optimización automática de las rutas.
              </span>
            </>
          ) : (
            <span className="muted">Nadie ha atendido avisos en los últimos 2 días.</span>
          )}
        </div>
      ) : (
        <div className="avisos__list">
          {days.map((d) => (
            <section key={d.label}>
              <h3 className="avisos__day">{d.label}</h3>
              <ul className="plain-list">
                {d.avisos.map((a) => (
                  <AvisoItem key={a.id} aviso={a} busy={attend.isPending || attendAll.isPending} onAttend={() => attend.mutate(a.id)} onClose={onClose} />
                ))}
              </ul>
            </section>
          ))}
        </div>
      )}
    </Dialog>
  );
}

function AvisoItem({ aviso: a, busy, onAttend, onClose }: { aviso: AvisoOficina; busy: boolean; onAttend: () => void; onClose: () => void }) {
  const kind = KIND[a.kind];
  // The checklist names its ruta and chofer in the text; the plate repeats only when the text does not say it.
  const subject = a.invitadoName ?? (a.unidadPlate && !a.text.includes(a.unidadPlate) ? a.unidadPlate : null);
  return (
    <li className={`aviso${a.attendedAt ? ' aviso--attended' : ''}`}>
      <span className={`aviso__icon tone-${kind.tone}`}>
        <KindIcon kind={a.kind} />
      </span>
      <div className="aviso__body">
        <div className="aviso__head">
          <strong>{kind.name}</strong>
          {subject && <span className="aviso__subject">{subject}</span>}
          <span className="aviso__time">{time(a.createdAt)}</span>
        </div>
        <p className="aviso__text">{a.text}</p>
        <div className="aviso__actions">
          {a.pedidoId && (
            <Link to={`/pedidos?pedido=${a.pedidoId}`} onClick={onClose}>
              Ver pedido {a.pedidoId}
            </Link>
          )}
          {a.rutaDate ? (
            <Link to={`/rutas?fecha=${a.rutaDate}`} onClick={onClose}>
              Ver en Rutas
            </Link>
          ) : (
            a.unidadId && (
              <Link to={`/unidades?unidad=${a.unidadId}`} onClick={onClose}>
                Ver unidad {a.unidadPlate}
              </Link>
            )
          )}
          {a.attendedAt ? (
            <span className="aviso__done">
              <CheckIcon /> Atendido{a.attendedByName ? ` por ${a.attendedByName}` : ''} · {dayLabel(a.attendedAt).toLowerCase()}, {time(a.attendedAt)}
            </span>
          ) : (
            <button type="button" className="small aviso__attend" disabled={busy} onClick={onAttend}>
              <CheckIcon /> Atendido
            </button>
          )}
        </div>
      </div>
    </li>
  );
}
