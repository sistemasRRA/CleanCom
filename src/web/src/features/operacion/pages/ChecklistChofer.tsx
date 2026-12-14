import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { useCanEdit } from '../hooks/useCanEdit';
import { keys } from '../../../shared/api/queryKeys';
import '../../../shared/api/client';
import { CAMERAS, type ChecklistItem } from '../types/catalogs';
import { displayValue, type Setting } from '../types/settings';
import { ActiveBadge, QueryState } from '../../../shared/components/Page';
import { useSave } from '../../../shared/hooks/useSave';
import { optional } from '../../../shared/utils/format';
import { Dialog } from '../../../shared/components/Dialog';
import { Checkbox, Field } from '../../../shared/components/Form';
import { ChangeValue } from '../components/ChangeValue';
import { operacionApi } from '../services/operacionApi';

/** The settings of the checklist shown with it, so they are changed in the same place. */
const CHECKLIST_SETTINGS = ['Checklist.ToleranciaMinutos', 'Checklist.CorreosAviso'];

/**
 * Operación › Checklist del chofer (docs/03-reglas-de-negocio.md, Checklist del turno): the points the chofer checks
 * with a photo when starting and closing the shift, the tolerance and who gets the email when one is missing.
 */
export function ChecklistChofer() {
  const canEdit = useCanEdit();
  const items = useQuery({ queryKey: keys.checklistItems, queryFn: () => operacionApi.listChecklistItems() });
  const settings = useQuery({ queryKey: keys.settings, queryFn: () => operacionApi.listSettings() });
  const [editing, setEditing] = useState<ChecklistItem | 'new' | null>(null);
  const [changing, setChanging] = useState<Setting | null>(null);
  const own = (settings.data ?? []).filter((s) => CHECKLIST_SETTINGS.includes(s.key));
  const nextOrder = Math.max(0, ...(items.data ?? []).map((i) => i.sortOrder)) + 10;

  return (
    <div className="stack">
      <section className="card">
        <div className="card__header">
          <h2>Aviso por correo</h2>
        </div>
        <p className="muted">
          El chofer no puede iniciar su turno sin el checklist de inicio. Si a la hora de salida de la base (o de regreso de la ruta) más la
          tolerancia falta el checklist o alguna foto, se manda un correo a estos destinatarios y queda un aviso en la campana.
        </p>
        <QueryState loading={settings.isPending} error={settings.error}>
          <div className="table-wrap">
            <table>
              <tbody>
                {own.map((s) => (
                  <tr key={s.key}>
                    <td>
                      <div>{s.description}</div>
                      <code className="muted">{s.key}</code>
                    </td>
                    <td>
                      <strong>{displayValue(s.type, s.value)}</strong>
                    </td>
                    <td className="end">
                      {canEdit && (
                        <button type="button" className="small" onClick={() => setChanging(s)}>
                          Cambiar
                        </button>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </QueryState>
      </section>

      <section className="card">
        <div className="card__header">
          <h2>Puntos del checklist</h2>
          {canEdit && (
            <button type="button" onClick={() => setEditing('new')}>
              Nuevo punto
            </button>
          )}
        </div>
        <p className="muted">
          En cada punto el chofer marca Bien o Con problemas (con un comentario) y toma la foto. Un punto que se quita deja de pedirse; los
          turnos que ya lo contestaron lo conservan.
        </p>
        <QueryState loading={items.isPending} error={items.error}>
          <div className="table-wrap">
            <table>
              <thead>
                <tr>
                  <th>Orden</th>
                  <th>Punto</th>
                  <th>Se pide</th>
                  <th>Foto</th>
                  <th>Estado</th>
                  <th></th>
                </tr>
              </thead>
              <tbody>
                {items.data?.map((i) => (
                  <tr key={i.id} className={i.active ? '' : 'inactive'}>
                    <td className="muted">{i.sortOrder}</td>
                    <td>
                      <strong>{i.name}</strong>
                      {i.hint && <div className="muted">{i.hint}</div>}
                    </td>
                    <td>{i.atStart && i.atEnd ? 'Inicio y cierre' : i.atStart ? 'Inicio' : 'Cierre'}</td>
                    <td>{i.requiresPhoto ? `Cámara ${CAMERAS[i.camera].toLowerCase()}` : <span className="muted">Sin foto</span>}</td>
                    <td>
                      <ActiveBadge active={i.active} />
                    </td>
                    <td className="end">
                      {canEdit && (
                        <button type="button" className="small" onClick={() => setEditing(i)}>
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
      </section>

      {editing && <ItemForm item={editing === 'new' ? null : editing} nextOrder={nextOrder} onClose={() => setEditing(null)} />}
      {changing && <ChangeValue setting={changing} onClose={() => setChanging(null)} />}
    </div>
  );
}

function ItemForm({ item, nextOrder, onClose }: { item: ChecklistItem | null; nextOrder: number; onClose: () => void }) {
  const [name, setName] = useState(item?.name ?? '');
  const [hint, setHint] = useState(item?.hint ?? '');
  const [sortOrder, setSortOrder] = useState(String(item?.sortOrder ?? nextOrder));
  const [requiresPhoto, setRequiresPhoto] = useState(item?.requiresPhoto ?? true);
  const [camera, setCamera] = useState<ChecklistItem['camera']>(item?.camera ?? 'Trasera');
  const [atStart, setAtStart] = useState(item?.atStart ?? true);
  const [atEnd, setAtEnd] = useState(item?.atEnd ?? true);
  const [active, setActive] = useState(item?.active ?? true);
  const save = useSave(
    () => {
      const body = { name: name.trim(), hint: optional(hint), sortOrder: Number(sortOrder) || 0, requiresPhoto, camera, atStart, atEnd, active };
      return item ? operacionApi.updateChecklistItem(item.id, body) : operacionApi.createChecklistItem(body);
    },
    { refetch: [keys.checklistItems], message: 'Punto del checklist guardado.', onDone: onClose },
  );
  return (
    <Dialog
      title={item ? `Editar ${item.name}` : 'Nuevo punto del checklist'}
      onClose={onClose}
      onSubmit={() => save.mutate(undefined)}
      busy={save.isPending}
      error={save.error}
    >
      <Field label="Punto" hint="Lo que el chofer revisa, como lo verá en la app.">
        <input autoFocus value={name} onChange={(e) => setName(e.target.value)} maxLength={100} required />
      </Field>
      <Field label="Ayuda" hint="Opcional. Se muestra debajo del punto, por ejemplo: asientos, palanca y limpieza.">
        <input value={hint} onChange={(e) => setHint(e.target.value)} maxLength={200} />
      </Field>
      <Field label="Orden" hint="Los puntos se muestran del número menor al mayor.">
        <input type="number" min={0} max={10000} value={sortOrder} onChange={(e) => setSortOrder(e.target.value)} required />
      </Field>
      <Checkbox checked={atStart} onChange={setAtStart}>
        Se pide al iniciar el turno
      </Checkbox>
      <Checkbox checked={atEnd} onChange={setAtEnd}>
        Se pide al cerrar el turno
      </Checkbox>
      <Checkbox checked={requiresPhoto} onChange={setRequiresPhoto}>
        Pide foto
      </Checkbox>
      {requiresPhoto && (
        <Field label="Cámara">
          <select value={camera} onChange={(e) => setCamera(e.target.value as ChecklistItem['camera'])}>
            {Object.entries(CAMERAS).map(([key, label]) => (
              <option key={key} value={key}>
                {label}
              </option>
            ))}
          </select>
        </Field>
      )}
      <Checkbox checked={active} onChange={setActive}>
        Activo
      </Checkbox>
    </Dialog>
  );
}
