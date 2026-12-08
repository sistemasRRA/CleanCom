import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { API_URL } from '../../../shared/api/client';
import { keys } from '../../../shared/api/queryKeys';
import { QueryState } from '../../../shared/components/Page';
import { useNotify } from '../../../shared/components/Toasts';
import { useAction } from '../../../shared/hooks/useSave';
import { formatDateTime } from '../../../shared/utils/dates';
import { procesosApi } from '../services/procesosApi';
import { STATE_BADGE } from '../types/procesos';

/**
 * Usuarios › Procesos (SuperUser and Administración): the nightly jobs (CRM status, paradas fijas, fleet notices, KPIs), how their
 * last run went, running one now and the Hangfire dashboard with the detail and the errors.
 */
export function Procesos() {
  const procesos = useQuery({ queryKey: keys.procesos, queryFn: procesosApi.list, refetchInterval: 10_000 });
  const run = useAction(procesosApi.run, [keys.procesos], 'El proceso quedó en fila; en unos segundos verás cómo terminó.');
  const notify = useNotify();
  const [opening, setOpening] = useState(false);

  // The tab is opened on the click (a tab opened after waiting for the API is blocked by the browser) and then sent to
  // the dashboard's one-minute link.
  const openPanel = async () => {
    const tab = window.open('', '_blank');
    setOpening(true);
    try {
      const { path } = await procesosApi.panel();
      if (tab) {
        tab.opener = null;
        tab.location.href = `${API_URL}${path}`;
      }
    } catch (e) {
      tab?.close();
      notify((e as Error).message, true);
    } finally {
      setOpening(false);
    }
  };

  return (
    <section className="card">
      <div className="card__header">
        <div>
          <h2>Procesos</h2>
          <p className="muted">
            Lo que el sistema hace solo cada noche (hora de Ciudad de México). Si uno falla, se reintenta; el panel muestra el
            detalle de cada ejecución y su error.
          </p>
        </div>
        <button type="button" onClick={openPanel} disabled={opening}>
          {opening ? 'Abriendo…' : 'Abrir panel de procesos'}
        </button>
      </div>
      <QueryState loading={procesos.isPending} error={procesos.error}>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Proceso</th>
                <th>Cuándo corre</th>
                <th>Última vez</th>
                <th>Resultado</th>
                <th>Siguiente</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {procesos.data?.map((p) => (
                <tr key={p.id}>
                  <td>
                    <strong>{p.name}</strong>
                    <div className="muted">{p.description}</div>
                  </td>
                  <td>{p.schedule}</td>
                  <td>{formatDateTime(p.lastRun)}</td>
                  <td>
                    {p.lastStateLabel ? (
                      <span className={`badge ${STATE_BADGE[p.lastState ?? ''] ?? ''}`}>{p.lastStateLabel}</span>
                    ) : (
                      <span className="muted">Aún no corre</span>
                    )}
                  </td>
                  <td>{formatDateTime(p.nextRun)}</td>
                  <td className="end">
                    <button type="button" className="small" disabled={run.isPending} onClick={() => run.mutate(p.id)}>
                      Ejecutar ahora
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </QueryState>
    </section>
  );
}
