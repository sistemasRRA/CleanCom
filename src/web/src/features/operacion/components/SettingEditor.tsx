import { lazy, Suspense, useState, type KeyboardEvent } from 'react';
import { parsePoint } from '../../../shared/components/AddressLocation';
import { Loader } from '../../../shared/components/Loader';
import { emailList, type SettingType } from '../types/settings';

const LocationMap = lazy(() => import('../../../shared/components/LocationMap').then((m) => ({ default: m.LocationMap })));

/**
 * The input that fits each kind of value: a clock for hours, two for a range, a switch for yes or no, a number field,
 * tags for emails and a map for coordinates. The value is always the text the API stores ("13:00", "09:00-13:00",
 * "true", "19.36,-99.19", "a@x.mx, b@x.mx"); the API validates it when saving.
 */
export function SettingEditor({ type, value, onChange }: { type: SettingType; value: string; onChange: (v: string) => void }) {
  switch (type) {
    case 'Boolean':
      return (
        <label className="switch">
          <input type="checkbox" role="switch" checked={value === 'true'} onChange={(e) => onChange(e.target.checked ? 'true' : 'false')} />
          <span className="switch__track" aria-hidden="true" />
          <span>{value === 'true' ? 'Sí' : 'No'}</span>
        </label>
      );
    case 'Time':
      return <input type="time" className="setting-editor__time" autoFocus value={value} onChange={(e) => onChange(e.target.value)} required />;
    case 'TimeRange': {
      const [from = '', to = ''] = value.split('-');
      return (
        <div className="setting-editor__range">
          <input type="time" aria-label="Desde" autoFocus value={from} onChange={(e) => onChange(`${e.target.value}-${to}`)} required />
          <span className="muted">a</span>
          <input type="time" aria-label="Hasta" value={to} onChange={(e) => onChange(`${from}-${e.target.value}`)} required />
        </div>
      );
    }
    case 'Integer':
    case 'Decimal':
      return (
        <input
          type="number"
          inputMode={type === 'Integer' ? 'numeric' : 'decimal'}
          step={type === 'Integer' ? 1 : 'any'}
          className="setting-editor__number"
          autoFocus
          value={value}
          onChange={(e) => onChange(e.target.value)}
          required
        />
      );
    case 'EmailList':
      return <EmailTags value={value} onChange={onChange} />;
    case 'Coordinate':
      return <CoordinateEditor value={value} onChange={onChange} />;
    case 'Text':
      return value.length > 60 || value.includes('\n') ? (
        <textarea autoFocus rows={4} value={value} onChange={(e) => onChange(e.target.value)} />
      ) : (
        <input autoFocus value={value} onChange={(e) => onChange(e.target.value)} />
      );
  }
}

const looksLikeEmail = (e: string) => /^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(e);

/** One tag per email: Enter, comma or leaving the field adds what was typed (or pasted, several at once). */
function EmailTags({ value, onChange }: { value: string; onChange: (v: string) => void }) {
  const [draft, setDraft] = useState('');
  const list = emailList(value);
  const set = (next: string[]) => onChange([...new Set(next)].join(', '));

  function commit() {
    const added = emailList(draft);
    if (added.length > 0) set([...list, ...added]);
    setDraft('');
  }

  function keyDown(e: KeyboardEvent<HTMLInputElement>) {
    if (e.key === 'Enter' || e.key === ',' || e.key === ';') {
      e.preventDefault();
      commit();
    } else if (e.key === 'Backspace' && draft === '' && list.length > 0) {
      set(list.slice(0, -1));
    }
  }

  return (
    <div className="email-tags">
      {list.map((e) => (
        <span key={e} className={`email-tag${looksLikeEmail(e) ? '' : ' invalid'}`} title={looksLikeEmail(e) ? undefined : 'No parece un correo'}>
          {e}
          <button type="button" aria-label={`Quitar ${e}`} onClick={() => set(list.filter((x) => x !== e))}>
            ×
          </button>
        </span>
      ))}
      <input
        autoFocus
        value={draft}
        placeholder={list.length === 0 ? 'correo@ejemplo.mx' : 'Agregar otro…'}
        onChange={(e) => setDraft(e.target.value)}
        onKeyDown={keyDown}
        onBlur={commit}
        // Enter adds the email; it must not submit the dialog.
        enterKeyHint="done"
      />
    </div>
  );
}

/** "latitud, longitud" with the map: click or drag the pin; a Google Maps link also works. */
function CoordinateEditor({ value, onChange }: { value: string; onChange: (v: string) => void }) {
  const point = parsePoint(value);
  return (
    <div className="setting-editor__coordinate">
      <input autoFocus value={value} onChange={(e) => onChange(e.target.value)} placeholder="19.4326, -99.1332" required />
      <Suspense
        fallback={
          <div className="location-map">
            <Loader label="Cargando mapa…" />
          </div>
        }
      >
        <LocationMap point={point} onChange={(p) => onChange(`${p.lat},${p.lng}`)} />
      </Suspense>
    </div>
  );
}
