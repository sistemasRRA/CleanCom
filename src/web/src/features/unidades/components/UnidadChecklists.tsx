import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { QueryState } from '../../../shared/components/Page';
import { momentState, ShiftChecklist } from '../../../shared/components/ShiftChecklist';
import { checklistsKey } from '../services/queryKeys';
import { unidadesApi } from '../services/unidadesApi';

/**
 * The checklists of the unidad's shifts in the last 30 days (GET /unidades/{id}/checklists), newest first: the start and
 * the end of each shift, opened one at a time with its points and photos.
 */
export function UnidadChecklists({ id }: { id: number }) {
  const list = useQuery({ queryKey: checklistsKey(id), queryFn: () => unidadesApi.checklists(id, { dias: 30 }) });
  const [open, setOpen] = useState<number | null>(null);
  return (
    <QueryState loading={list.isPending} error={list.error}>
      {list.data?.length === 0 ? (
        <div className="empty">Sin turnos con esta unidad en los últimos 30 días.</div>
      ) : (
        <ul className="plain-list unidad-docs">
          {list.data?.map((c) => {
            const start = momentState(c.start);
            const end = momentState(c.end);
            return (
              <li key={c.rutaDiaId} style={{ display: 'grid', gap: 8 }}>
                <span className="actions" style={{ justifyContent: 'space-between' }}>
                  <span>
                    <strong>{c.dateLabel}</strong> · Ruta {c.rutaCode} · {c.choferName ?? 'Sin chofer'}
                  </span>
                  <span className="actions tight">
                    <span className={`badge ${start.tone}`}>Inicio: {start.name}</span>
                    <span className={`badge ${end.tone}`}>Cierre: {end.name}</span>
                    <button type="button" className="small" onClick={() => setOpen(open === c.rutaDiaId ? null : c.rutaDiaId)}>
                      {open === c.rutaDiaId ? 'Ocultar' : 'Ver'}
                    </button>
                  </span>
                </span>
                {open === c.rutaDiaId && <ShiftChecklist checklist={c} title={`${c.dateLabel} · Ruta ${c.rutaCode}`} />}
              </li>
            );
          })}
        </ul>
      )}
    </QueryState>
  );
}
