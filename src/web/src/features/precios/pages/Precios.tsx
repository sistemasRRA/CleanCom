import { useEffect, useState } from 'react';
import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { keys } from '../../../shared/api/queryKeys';
import { PageHeader, QueryState } from '../../../shared/components/Page';
import { useConfirm } from '../../../shared/components/Toasts';
import { useSave } from '../../../shared/hooks/useSave';
import { useSession } from '../../../shared/session/Session';
import { preciosApi } from '../services/preciosApi';
import { UNIT, type PrecioUnit, type Precios as PreciosData } from '../types/precios';

// The list as it is edited: `key` keeps React rows stable while items move; amounts are text while typed.
type DraftItem = { key: string; id: number | null; name: string; amount: string; unit: PrecioUnit };
type DraftGroup = { key: string; lineaServicioId: number | null; name: string; icon: string; items: DraftItem[] };

let nextKey = 0;
const newKey = () => `n${++nextKey}`;

function toDraft(data: PreciosData): DraftGroup[] {
  return data.groups.map((g) => ({
    key: `g${g.lineaServicioId}`,
    lineaServicioId: g.lineaServicioId,
    name: g.name,
    icon: g.icon ?? '',
    items: g.items.map((p) => ({ key: `p${p.id}`, id: p.id, name: p.name, amount: String(p.amount), unit: p.unit })),
  }));
}

function move<T>(list: T[], index: number, by: number) {
  const to = index + by;
  if (to < 0 || to >= list.length) return list;
  const copy = [...list];
  [copy[index], copy[to]] = [copy[to], copy[index]];
  return copy;
}

export function Precios() {
  const canEdit = useSession().can('precios', 'edit');
  const ask = useConfirm();
  const precios = useQuery({ queryKey: keys.precios, queryFn: preciosApi.list });
  const [groups, setGroups] = useState<DraftGroup[]>([]);
  const [note, setNote] = useState('');
  const [dirty, setDirty] = useState(false);

  // Take the saved list when it arrives, unless there are changes not saved yet.
  useEffect(() => {
    if (precios.data && !dirty) {
      setGroups(toDraft(precios.data));
      setNote(precios.data.note);
    }
  }, [precios.data, dirty]);

  const reset = () => setDirty(false);
  const save = useSave(preciosApi.save, { refetch: [keys.precios, keys.lineasServicio], message: 'Precios guardados.', onDone: reset });
  const restore = useSave(preciosApi.restore, {
    refetch: [keys.precios, keys.lineasServicio],
    message: 'Se cargó la lista original.',
    onDone: reset,
  });

  function change(update: (list: DraftGroup[]) => DraftGroup[]) {
    setGroups(update);
    setDirty(true);
  }
  const changeGroup = (key: string, update: (g: DraftGroup) => DraftGroup) => change((list) => list.map((g) => (g.key === key ? update(g) : g)));
  const changeItem = (group: string, key: string, update: Partial<DraftItem>) =>
    changeGroup(group, (g) => ({ ...g, items: g.items.map((i) => (i.key === key ? { ...i, ...update } : i)) }));

  async function removeGroup(g: DraftGroup) {
    const confirmed = await ask(`¿Quitar el grupo ${g.name || 'sin nombre'}?`, {
      detail: g.lineaServicioId
        ? 'Al guardar, también se da de baja su línea de servicio: ya no aparece al agendar.'
        : 'El grupo todavía no se ha guardado.',
      confirmText: 'Quitar grupo',
      danger: true,
    });
    if (confirmed) change((list) => list.filter((x) => x.key !== g.key));
  }

  async function confirmRestore() {
    const confirmed = await ask('¿Regresar a la lista original?', {
      detail: `Se cargan los precios de la ${precios.data?.listName ?? 'lista original'} y se pierden los cambios hechos a la lista.`,
      confirmText: 'Regresar a la lista original',
      danger: true,
    });
    if (confirmed) restore.mutate(undefined);
  }

  function submit() {
    save.mutate({
      note,
      groups: groups.map((g) => ({
        lineaServicioId: g.lineaServicioId,
        name: g.name.trim(),
        icon: g.icon.trim() || null,
        items: g.items.map((i) => ({ id: i.id, name: i.name.trim(), amount: Number(i.amount), unit: i.unit })),
      })),
    });
  }

  const busy = save.isPending || restore.isPending;

  return (
    <div className="stack precios-editor">
      <PageHeader
        title="Precios"
        description="La lista que se usa para cotizar en Responder rápido y en la app del invitado. Cada grupo es una línea de servicio de Agendar."
      >
        <Link to="/responder-rapido?tab=precios" className="button">
          Ver la cotización
        </Link>
      </PageHeader>

      <QueryState loading={precios.isPending} error={precios.error}>
        {precios.data && (
          <>
            <section className="card">
              <div className="card__header">
                <strong>Descuentos y promociones del cotizador</strong>
                <Link to="/promociones">Editar en Promociones</Link>
              </div>
              <div className="card__body">
                {precios.data.promociones.length === 0 ? (
                  <p className="muted">
                    No hay promociones activas de porcentaje o monto: en la cotización solo se puede escribir un descuento a mano.
                  </p>
                ) : (
                  <div className="actions">
                    {precios.data.promociones.map((p) => (
                      <span key={p.id} className="badge brand" title={p.name}>
                        {p.label}
                      </span>
                    ))}
                  </div>
                )}
                <p className="muted precios-editor__hint">
                  Son las promociones activas de tipo porcentaje o monto. Además, quien cotiza puede escribir un descuento a mano.
                </p>
              </div>
            </section>

            <section className="card">
              <div className="card__header">
                <strong>Nota al final de cada cotización</strong>
              </div>
              <div className="card__body">
                <textarea
                  rows={2}
                  maxLength={500}
                  value={note}
                  disabled={!canEdit}
                  placeholder="Por ejemplo: Precios con IVA. Recolección y entrega sin costo."
                  onChange={(e) => {
                    setNote(e.target.value);
                    setDirty(true);
                  }}
                />
              </div>
            </section>

            {groups.map((g, gi) => (
              <section key={g.key} className="card">
                <div className="card__header precios-editor__group">
                  <input
                    className="precios-editor__icon"
                    value={g.icon}
                    maxLength={16}
                    disabled={!canEdit}
                    aria-label="Ícono del grupo"
                    placeholder="🧺"
                    onChange={(e) => changeGroup(g.key, (x) => ({ ...x, icon: e.target.value }))}
                  />
                  <input
                    className="precios-editor__name"
                    value={g.name}
                    maxLength={100}
                    disabled={!canEdit}
                    aria-label="Nombre del grupo"
                    placeholder="Nombre del grupo"
                    onChange={(e) => changeGroup(g.key, (x) => ({ ...x, name: e.target.value }))}
                  />
                  {canEdit && (
                    <div className="actions tight">
                      <button type="button" className="small" disabled={gi === 0} title="Subir grupo" onClick={() => change((l) => move(l, gi, -1))}>
                        ↑
                      </button>
                      <button
                        type="button"
                        className="small"
                        disabled={gi === groups.length - 1}
                        title="Bajar grupo"
                        onClick={() => change((l) => move(l, gi, 1))}
                      >
                        ↓
                      </button>
                      <button type="button" className="small danger" onClick={() => removeGroup(g)}>
                        Quitar grupo
                      </button>
                    </div>
                  )}
                </div>
                <div className="card__body precios-editor__items">
                  {g.items.length === 0 && <p className="muted">Sin prendas: el grupo no aparece al cotizar.</p>}
                  {g.items.map((item, ii) => (
                    <div key={item.key} className="precios-editor__item">
                      <input
                        value={item.name}
                        maxLength={150}
                        disabled={!canEdit}
                        aria-label="Prenda o servicio"
                        placeholder="Prenda o servicio"
                        onChange={(e) => changeItem(g.key, item.key, { name: e.target.value })}
                      />
                      <label className="precios-editor__amount">
                        <span>$</span>
                        <input
                          type="number"
                          min={0}
                          step="0.5"
                          value={item.amount}
                          disabled={!canEdit}
                          aria-label="Precio"
                          onChange={(e) => changeItem(g.key, item.key, { amount: e.target.value })}
                        />
                      </label>
                      <select
                        value={item.unit}
                        disabled={!canEdit}
                        aria-label="Se cobra por"
                        onChange={(e) => changeItem(g.key, item.key, { unit: e.target.value as PrecioUnit })}
                      >
                        {(Object.keys(UNIT) as PrecioUnit[]).map((u) => (
                          <option key={u} value={u}>
                            {UNIT[u]}
                          </option>
                        ))}
                      </select>
                      {canEdit && (
                        <div className="actions tight">
                          <button
                            type="button"
                            className="small"
                            disabled={ii === 0}
                            title="Subir"
                            onClick={() => changeGroup(g.key, (x) => ({ ...x, items: move(x.items, ii, -1) }))}
                          >
                            ↑
                          </button>
                          <button
                            type="button"
                            className="small"
                            disabled={ii === g.items.length - 1}
                            title="Bajar"
                            onClick={() => changeGroup(g.key, (x) => ({ ...x, items: move(x.items, ii, 1) }))}
                          >
                            ↓
                          </button>
                          <button
                            type="button"
                            className="small danger"
                            title="Quitar"
                            onClick={() => changeGroup(g.key, (x) => ({ ...x, items: x.items.filter((i) => i.key !== item.key) }))}
                          >
                            ✕
                          </button>
                        </div>
                      )}
                    </div>
                  ))}
                  {canEdit && (
                    <button
                      type="button"
                      className="link"
                      onClick={() =>
                        changeGroup(g.key, (x) => ({ ...x, items: [...x.items, { key: newKey(), id: null, name: '', amount: '', unit: 'Pieza' }] }))
                      }
                    >
                      + Agregar prenda
                    </button>
                  )}
                </div>
              </section>
            ))}

            {canEdit && (
              <div className="actions precios-editor__footer">
                <button type="button" onClick={() => change((l) => [...l, { key: newKey(), lineaServicioId: null, name: '', icon: '', items: [] }])}>
                  + Agregar grupo
                </button>
                <span className="precios-editor__spacer" />
                <button type="button" disabled={busy} onClick={confirmRestore}>
                  Regresar a la lista original
                </button>
                {dirty && (
                  <button type="button" disabled={busy} onClick={reset}>
                    Descartar cambios
                  </button>
                )}
                <button type="button" className="primary" disabled={busy || !dirty} onClick={submit}>
                  Guardar precios
                </button>
              </div>
            )}
            {!canEdit && <p className="muted">Solo puedes ver la lista; los cambios los hace quien edita Precios.</p>}
          </>
        )}
      </QueryState>
    </div>
  );
}
