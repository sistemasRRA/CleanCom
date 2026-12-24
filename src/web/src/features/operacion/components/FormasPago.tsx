import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { useCanEdit } from '../hooks/useCanEdit';
import { keys } from '../../../shared/api/queryKeys';
import { formasPagoApi } from '../../../shared/api/formasPagoApi';
import type { FormaPago } from '../types/catalogs';
import { ActiveBadge, QueryState } from '../../../shared/components/Page';
import { useSave } from '../../../shared/hooks/useSave';
import { Dialog } from '../../../shared/components/Dialog';
import { Checkbox, Field } from '../../../shared/components/Form';
import { operacionApi } from '../services/operacionApi';

/**
 * Formas de pago (docs/03-reglas-de-negocio.md, Cobro): the ones the chofer can choose when closing a visit and declares
 * when closing the shift, in this order. One turned off stops being offered; what was charged with it keeps its name.
 */
export function FormasPago() {
  const canEdit = useCanEdit();
  const formas = useQuery({ queryKey: [...keys.formasPago, false], queryFn: () => formasPagoApi.list(false) });
  const [editing, setEditing] = useState<FormaPago | 'new' | null>(null);
  const nextOrder = Math.max(0, ...(formas.data ?? []).map((f) => f.sortOrder)) + 10;

  return (
    <section className="card">
      <div className="card__header">
        <h2>Formas de pago</h2>
        {canEdit && (
          <button type="button" onClick={() => setEditing('new')}>
            Nueva forma de pago
          </button>
        )}
      </div>
      <p className="muted">
        Las activas son las que el chofer elige al cerrar una visita y declara al cerrar su turno. Una que se desactiva deja de ofrecerse; los
        cobros que ya la usaron la conservan y siguen contando en su corte.
      </p>
      <QueryState loading={formas.isPending} error={formas.error}>
        <div className="table-wrap">
          <table>
            <thead>
              <tr>
                <th>Orden</th>
                <th>Nombre</th>
                <th>Estado</th>
                <th></th>
              </tr>
            </thead>
            <tbody>
              {formas.data?.map((f) => (
                <tr key={f.id} className={f.active ? '' : 'inactive'}>
                  <td className="muted">{f.sortOrder}</td>
                  <td>
                    <strong>{f.name}</strong>
                  </td>
                  <td>
                    <ActiveBadge active={f.active} />
                  </td>
                  <td className="end">
                    {canEdit && (
                      <button type="button" className="small" onClick={() => setEditing(f)}>
                        Editar
                      </button>
                    )}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </QueryState>
      {editing && <FormaPagoForm forma={editing === 'new' ? null : editing} nextOrder={nextOrder} onClose={() => setEditing(null)} />}
    </section>
  );
}

function FormaPagoForm({ forma, nextOrder, onClose }: { forma: FormaPago | null; nextOrder: number; onClose: () => void }) {
  const [name, setName] = useState(forma?.name ?? '');
  const [sortOrder, setSortOrder] = useState(String(forma?.sortOrder ?? nextOrder));
  const [active, setActive] = useState(forma?.active ?? true);
  const save = useSave(
    () => {
      const body = { name: name.trim(), sortOrder: Number(sortOrder) || 0, active };
      return forma ? operacionApi.updateFormaPago(forma.id, body) : operacionApi.createFormaPago(body);
    },
    { refetch: [keys.formasPago], message: 'Forma de pago guardada.', onDone: onClose },
  );
  return (
    <Dialog
      title={forma ? `Editar ${forma.name}` : 'Nueva forma de pago'}
      onClose={onClose}
      onSubmit={() => save.mutate(undefined)}
      busy={save.isPending}
      error={save.error}
    >
      <Field label="Nombre" hint="Como la verá el chofer, por ejemplo: Vales de despensa.">
        <input autoFocus value={name} onChange={(e) => setName(e.target.value)} maxLength={50} required />
      </Field>
      <Field label="Orden" hint="Se muestran del número menor al mayor.">
        <input type="number" min={0} max={10000} value={sortOrder} onChange={(e) => setSortOrder(e.target.value)} required />
      </Field>
      <Checkbox checked={active} onChange={setActive}>
        Activa
      </Checkbox>
    </Dialog>
  );
}
