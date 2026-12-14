import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { QueryState } from '../../../shared/components/Page';
import { ShiftChecklist } from '../../../shared/components/ShiftChecklist';
import { addDays, todayInMexicoCity } from '../../../shared/utils/dates';
import { evidenciasApi } from '../services/evidenciasApi';
import { checklistKey } from '../services/queryKeys';

/**
 * Checklist of the shifts of a day (GET /checklist/turnos): per ruta, the start and the end with each point, its
 * comment and photo, what is missing and the email that was sent (docs/03-reglas-de-negocio.md, Checklist del turno).
 */
export function ChecklistTab() {
  const [fecha, setFecha] = useState(todayInMexicoCity);
  const day = useQuery({ queryKey: [...checklistKey, fecha], queryFn: () => evidenciasApi.checklist({ fecha }) });
  const d = day.data;

  return (
    <>
      <section className="card">
        <div className="card__header">
          <div className="actions">
            <button type="button" className="small" onClick={() => setFecha(addDays(fecha, -1))} aria-label="Día anterior">
              ‹
            </button>
            <input type="date" value={fecha} onChange={(e) => e.target.value && setFecha(e.target.value)} style={{ width: 'auto' }} />
            <button type="button" className="small" onClick={() => setFecha(addDays(fecha, 1))} aria-label="Día siguiente">
              ›
            </button>
            {fecha !== todayInMexicoCity() && (
              <button type="button" className="small" onClick={() => setFecha(todayInMexicoCity())}>
                Hoy
              </button>
            )}
          </div>
          {d && (
            <span className="muted">
              <strong className="caja-label">{d.label}</strong>
              {d.incomplete > 0 && ` · ${d.incomplete} ${d.incomplete === 1 ? 'turno incompleto' : 'turnos incompletos'}`}
            </span>
          )}
        </div>
        <p className="muted caja-hint">
          El chofer hace el checklist con fotos al iniciar y al cerrar su turno. Si falta algo pasada la tolerancia, se avisa por correo y en la
          campana. Los puntos y los correos se cambian en Operación › Checklist del chofer.
        </p>
      </section>
      <QueryState loading={day.isPending} error={day.error}>
        {d && d.turnos.length === 0 && (
          <section className="card">
            <p className="muted">Ninguna ruta trabaja este día.</p>
          </section>
        )}
        {d?.turnos.map((t) => (
          <ShiftChecklist
            key={t.rutaDiaId}
            checklist={t}
            title={`Ruta ${t.rutaCode} · ${t.choferName ?? 'Sin chofer'}${t.unidadPlate ? ` · ${t.unidadPlate}` : ''}`}
          />
        ))}
      </QueryState>
    </>
  );
}
