import { useEffect, useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { useSearchParams } from 'react-router';
import { keys } from '../../../shared/api/queryKeys';
import { operacionApi } from '../services/operacionApi';
import { displayValue } from '../types/settings';
import { useSession } from '../../../shared/session/Session';
import { useRutas } from '../services/queries';
import { type Ruta, shortTime } from '../types/rutasZonas';
import { ActiveBadge, QueryState } from '../../../shared/components/Page';
import { RutaForm } from '../components/RutaForm';

// ---------------- Rutas ----------------

export function Rutas() {
  const canEdit = useSession().can('operacion', 'edit');
  const rutas = useRutas();
  const [editing, setEditing] = useState<Ruta | 'new' | null>(null);
  const settings = useQuery({ queryKey: keys.settings, queryFn: () => operacionApi.listSettings() });
  // From a rule of Reglas ("Cambiar" in its "Por ruta"): ?ruta=ID opens that ruta, or marks it without permission.
  const [params, setParams] = useSearchParams();
  const [marked, setMarked] = useState<number | null>(null);
  useEffect(() => {
    const id = Number(params.get('ruta'));
    const ruta = id ? rutas.data?.find((r) => r.id === id) : undefined;
    if (!ruta) return;
    if (canEdit) setEditing(ruta);
    else setMarked(ruta.id);
    setParams({}, { replace: true });
  }, [params, rutas.data, canEdit, setParams]);

  /** "general (14)": what a ruta without its own value uses. */
  function general(key: string) {
    const s = settings.data?.find((x) => x.key === key);
    return <span className="muted">{s ? `general (${displayValue(s.type, s.value)})` : 'general'}</span>;
  }

  return (
    <section className="card">
      <div className="card__header">
        <div>
          <h2>Rutas</h2>
          <p className="muted">Vacío en cupo, meta o regreso = usa la regla general de Operación.</p>
        </div>
        {canEdit && (
          <button type="button" className="primary" onClick={() => setEditing('new')}>
            Nueva ruta
          </button>
        )}
      </div>
      <QueryState loading={rutas.isPending} error={rutas.error}>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Código</th>
                <th>Nombre</th>
                <th>Cupo</th>
                <th>Meta</th>
                <th>Regreso</th>
                <th>Regreso sábado</th>
                <th>Estado</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {rutas.data?.map((r) => (
                <tr key={r.id} className={[r.active ? '' : 'inactive', marked === r.id ? 'highlight' : ''].join(' ').trim() || undefined}>
                  <td>
                    <span className="ruta-color" style={{ background: r.color }} />
                    <strong>{r.code}</strong>
                  </td>
                  <td>{r.name}</td>
                  <td className="num">{r.cupoParadas ?? general('Ruta.CupoParadas')}</td>
                  <td className="num">{r.recoleccionGoal ?? general('Ruta.MetaRecolecciones')}</td>
                  <td className="num">{shortTime(r.maxReturnTime) ?? general('Ruta.RegresoMaximo')}</td>
                  <td className="num">{shortTime(r.maxReturnTimeSaturday) ?? general('Ruta.RegresoMaximoSabado')}</td>
                  <td>
                    <ActiveBadge active={r.active} />
                  </td>
                  <td>
                    {canEdit && (
                      <button type="button" className="small" onClick={() => setEditing(r)}>
                        Editar
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
          {rutas.data?.length === 0 && <div className="empty">Todavía no hay rutas.</div>}
        </div>
      </QueryState>
      {editing && <RutaForm ruta={editing === 'new' ? null : editing} onClose={() => setEditing(null)} />}
    </section>
  );
}
