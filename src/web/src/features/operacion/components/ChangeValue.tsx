import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router';
import { displayValue, rutaValues, type Setting } from '../types/settings';
import { useRutas } from '../services/queries';
import { useSave } from '../../../shared/hooks/useSave';
import { optional } from '../../../shared/utils/format';
import { keys } from '../../../shared/api/queryKeys';
import { Dialog } from '../../../shared/components/Dialog';
import { Checkbox, Field } from '../../../shared/components/Form';
import { QueryState } from '../../../shared/components/Page';
import { formatDateTime } from '../../../shared/utils/dates';
import { operacionApi } from '../services/operacionApi';
import { SettingEditor } from './SettingEditor';

const TYPE_HINTS: Partial<Record<Setting['type'], string>> = {
  Decimal: 'Puede llevar decimales, con punto.',
  EmailList: 'Escribe un correo y presiona Enter o coma para agregarlo. También puedes pegar varios.',
  Coordinate: 'Haz clic en el mapa o arrastra el pin. También acepta la liga de Google Maps.',
};

/**
 * One rule of Operación: its value with the input that fits its type, "antes → después" while it changes, the option
 * to schedule it from a date and its history. Without permission to edit it only shows the value and the history.
 */
export function ChangeValue({ setting, onClose, canEdit = true }: { setting: Setting; onClose: () => void; canEdit?: boolean }) {
  const [value, setValue] = useState(setting.value);
  const [schedule, setSchedule] = useState(false);
  const [from, setFrom] = useState('');
  const [note, setNote] = useState('');
  const save = useSave(
    () =>
      operacionApi.updateSetting({
        key: setting.key,
        value,
        effectiveFrom: schedule && from ? mexicoCityToIso(from) : null,
        note: optional(note),
      }),
    { refetch: [keys.settings, keys.settingHistory(setting.key)], message: 'Regla actualizada.', onDone: onClose },
  );
  const changed = value !== setting.value;

  return (
    <Dialog
      title={setting.description}
      onClose={onClose}
      onSubmit={() => (canEdit && (changed || schedule) ? save.mutate(undefined) : onClose())}
      busy={save.isPending}
      submitText={canEdit ? (schedule ? 'Programar' : 'Guardar') : 'Cerrar'}
      hideCancel={!canEdit}
      error={save.error}
      className="setting-dialog"
    >
      <div className="setting-dialog__meta">
        <code>{setting.key}</code>
        <span className="muted">Vigente desde {formatDateTime(setting.effectiveFrom)}</span>
      </div>

      {setting.scheduled && (
        <div className="alert">
          Programado: cambia a <strong>{displayValue(setting.type, setting.scheduled.value)}</strong> el {formatDateTime(setting.scheduled.effectiveFrom)}.
          {canEdit && ' Guardar otro valor lo reemplaza.'}
        </div>
      )}

      {canEdit ? (
        <>
          <Field label="Valor" hint={TYPE_HINTS[setting.type]}>
            <SettingEditor type={setting.type} value={value} onChange={setValue} />
          </Field>
          {changed && (
            <div className="setting-dialog__diff" aria-live="polite">
              <span className="muted">Antes</span> <s>{displayValue(setting.type, setting.value)}</s>
              <span aria-hidden="true">→</span>
              <strong>{displayValue(setting.type, value)}</strong>
            </div>
          )}
          <Checkbox checked={schedule} onChange={setSchedule}>
            Programar a partir de una fecha
          </Checkbox>
          {schedule && (
            <Field label="Vigente desde (hora de Ciudad de México)">
              <input type="datetime-local" value={from} onChange={(e) => setFrom(e.target.value)} required />
            </Field>
          )}
          <Field label="Nota" hint="Opcional. Queda en el historial.">
            <input value={note} onChange={(e) => setNote(e.target.value)} />
          </Field>
        </>
      ) : (
        <div className="setting-dialog__current">{displayValue(setting.type, setting.value)}</div>
      )}

      {setting.perRuta && <PerRuta setting={setting} canEdit={canEdit} onClose={onClose} />}

      <SettingHistory settingKey={setting.key} type={setting.type} />
    </Dialog>
  );
}

/**
 * The rule's value in each ruta: its own (set in Operación › Rutas) or this general one, with a link to change it
 * there.
 */
function PerRuta({ setting, canEdit, onClose }: { setting: Setting; canEdit: boolean; onClose: () => void }) {
  const rutas = useRutas();
  const values = rutaValues(setting.key, rutas.data ?? []);
  return (
    <div className="setting-rutas">
      <div className="setting-rutas__title">
        <strong>Por ruta</strong>
        <span className="muted">Una ruta sin valor propio usa el general. Se cambia en Operación › Rutas.</span>
      </div>
      <QueryState loading={rutas.isPending} error={rutas.error}>
        <ul className="plain-list">
          {values.map(({ ruta, value }) => (
            <li key={ruta.id} className="setting-rutas__row">
              <span className="setting-rutas__dot" style={{ background: ruta.color }} aria-hidden="true" />
              <span>
                <strong>{ruta.code}</strong> <span className="muted">{ruta.name}</span>
              </span>
              <span className="setting-rutas__value">
                {value === null ? (
                  <span className="muted">general ({displayValue(setting.type, setting.value)})</span>
                ) : (
                  <strong>{displayValue(setting.type, value)}</strong>
                )}
              </span>
              <Link to={`../rutas?ruta=${ruta.id}`} relative="path" onClick={onClose}>
                {canEdit ? 'Cambiar' : 'Ver ruta'}
              </Link>
            </li>
          ))}
        </ul>
      </QueryState>
    </div>
  );
}

/** The changes of the rule, newest first, folded under "Historial". */
function SettingHistory({ settingKey, type }: { settingKey: string; type: Setting['type'] }) {
  const [open, setOpen] = useState(false);
  const query = useQuery({
    queryKey: keys.settingHistory(settingKey),
    queryFn: () => operacionApi.settingHistory({ key: settingKey }),
    enabled: open,
  });
  return (
    <details className="setting-history" onToggle={(e) => setOpen(e.currentTarget.open)}>
      <summary>Historial de cambios</summary>
      {open && (
        <QueryState loading={query.isPending} error={query.error}>
          {query.data?.length === 0 ? (
            <p className="muted">Sin cambios: tiene el valor inicial.</p>
          ) : (
            <ol className="setting-history__list">
              {query.data?.map((h) => (
                <li key={h.id}>
                  <strong>{displayValue(type, h.value)}</strong>
                  <span className="muted">
                    desde {formatDateTime(h.effectiveFrom)}
                    {h.createdAt !== h.effectiveFrom && ` · registrado ${formatDateTime(h.createdAt)}`}
                  </span>
                  {h.note && <span className="setting-history__note">{h.note}</span>}
                </li>
              ))}
            </ol>
          )}
        </QueryState>
      )}
    </details>
  );
}

/**
 * Turns "2026-11-20T13:00" typed in Mexico City time into ISO with its offset,
 * without assuming the offset: Intl provides it for that date.
 */
function mexicoCityToIso(local: string) {
  const asUtc = new Date(`${local}:00Z`);
  const zoneName = new Intl.DateTimeFormat('en-US', { timeZone: 'America/Mexico_City', timeZoneName: 'longOffset' })
    .formatToParts(asUtc)
    .find((p) => p.type === 'timeZoneName')?.value; // "GMT-06:00"
  const offset = zoneName?.replace('GMT', '') || '+00:00';
  return `${local}:00${offset}`;
}
