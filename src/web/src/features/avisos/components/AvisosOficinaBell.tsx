import { useEffect, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { createPortal } from 'react-dom';
import { Link } from 'react-router';
import { type Schemas } from '../../../shared/api/client';
import { keys } from '../../../shared/api/queryKeys';
import { useSession } from '../../../shared/session/Session';
import { useSave } from '../../../shared/hooks/useSave';
import { Dialog } from '../../../shared/components/Dialog';
import { formatDateTime } from '../../../shared/utils/dates';
import { avisosApi } from '../services/avisosApi';

export const avisosOficinaKey = ['avisos-oficina'] as const;

const OPEN_EVENT = 'cleancom:abrir-avisos-oficina';

/** Opens the bell's dialog from elsewhere (the home's "Avisos"). */
export function openAvisosOficina() {
  window.dispatchEvent(new Event(OPEN_EVENT));
}

const KIND: Record<Schemas['AvisoOficinaKind'], string> = {
  NuevoPedido: 'Pedido nuevo',
  CambioDeDia: 'Cambio de día',
  Cancelacion: 'Cancelación',
  FallaUnidad: 'Falla de unidad',
  VencimientoUnidad: 'Vencimiento de unidad',
  ChecklistTurno: 'Checklist de turno',
};

function BellIcon() {
  return (
    <svg
      width="18"
      height="18"
      viewBox="0 0 24 24"
      aria-hidden="true"
      fill="none"
      stroke="currentColor"
      strokeWidth="2"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      <path d="M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9" />
      <path d="M10.3 21a1.94 1.94 0 0 0 3.4 0" />
    </svg>
  );
}

/**
 * The office bell (menu): what the invitado did in the app (new pedido, day change, cancellation), the fallas the
 * chofer reported from the app and the unidades' dates that notify today (seguro, verificación, payments, service), so
 * the office sees it without opening each pedido or unidad. Anyone marks one as
 * attended for everyone. Reloads every minute.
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
        {pending > 0 && <span className="menu__bell-count">{pending}</span>}
      </button>
      {/* Outside the menu, so the menu styles do not reach its buttons. */}
      {open && createPortal(<AvisosOficinaDialog data={avisos.data} onClose={() => setOpen(false)} />, document.body)}
    </>
  );
}

function AvisosOficinaDialog({ data, onClose }: { data?: Schemas['AvisosOficinaDto']; onClose: () => void }) {
  const attend = useSave((id: number) => avisosApi.attendOficina(id), {
    // The home counts the same notices.
    refetch: [avisosOficinaKey, keys.inicio],
  });
  const list = data?.avisos ?? [];
  return (
    <Dialog title="Avisos" onClose={onClose} onSubmit={onClose} submitText="Cerrar" hideCancel error={attend.error}>
      {list.length === 0 && (
        <p className="muted">Sin avisos. Aquí aparece lo que los invitados hacen en la app (pedidos nuevos, cambios de día y cancelaciones), las fallas que reportan los choferes y los vencimientos, pagos y servicios de las unidades.</p>
      )}
      <ul className="plain-list">
        {list.map((a) => (
          <li key={a.id} className={a.attendedAt ? 'muted' : ''} style={{ display: 'grid', gap: 2 }}>
            <span>
              <strong>{KIND[a.kind]}</strong> · {a.invitadoName ?? a.unidadPlate} <span className="muted">· {formatDateTime(a.createdAt)}</span>
            </span>
            <span>{a.text}</span>
            <span className="actions tight">
              {a.unidadId && (
                <Link to={`/unidades?unidad=${a.unidadId}`} onClick={onClose}>
                  Ver unidad {a.unidadPlate}
                </Link>
              )}
              {a.pedidoId && (
                <Link to={`/pedidos?pedido=${a.pedidoId}`} onClick={onClose}>
                  Ver pedido {a.pedidoId}
                </Link>
              )}
              {a.attendedAt ? (
                <span className="muted">Atendido {formatDateTime(a.attendedAt)}</span>
              ) : (
                <button type="button" className="small" disabled={attend.isPending} onClick={() => attend.mutate(a.id)}>
                  Atendido
                </button>
              )}
            </span>
          </li>
        ))}
      </ul>
    </Dialog>
  );
}
