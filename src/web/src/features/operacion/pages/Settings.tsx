import { useQuery } from '@tanstack/react-query';
import { useEffect, useRef, useState } from 'react';
import { useSession } from '../../../shared/session/Session';
import { keys } from '../../../shared/api/queryKeys';
import { QueryState } from '../../../shared/components/Page';
import { formatDateTime } from '../../../shared/utils/dates';
import { displayValue, emailList, groupSettings, matches, rutaValues, type Ruta, type Setting } from '../types/settings';
import { useRutas } from '../services/queries';
import { ChangeValue } from '../components/ChangeValue';
import { operacionApi } from '../services/operacionApi';

/**
 * Operación › Reglas: every configurable value (docs/03-reglas-de-negocio.md, Configuración), in groups with a
 * search and an index. A click on a rule opens it: its value with the input of its type, scheduling and history.
 */
export function Settings() {
  const canEdit = useSession().can('operacion', 'edit');
  const query = useQuery({ queryKey: keys.settings, queryFn: () => operacionApi.listSettings() });
  const rutas = useRutas();
  const [open, setOpen] = useState<Setting | null>(null);
  const [search, setSearch] = useState('');
  const searchRef = useRef<HTMLInputElement>(null);
  const mainRef = useRef<HTMLDivElement>(null);
  // The search stays at the top while the list scrolls (with a shadow once it floats), and the index marks the group
  // being read.
  const [stuck, setStuck] = useState(false);
  const [active, setActive] = useState<string | null>(null);

  useEffect(() => {
    function scroll() {
      const main = mainRef.current;
      if (!main) return;
      // Below the sticky tabs of Operación.
      const top = parseFloat(getComputedStyle(main).getPropertyValue('--tabs-h')) || 0;
      setStuck(main.getBoundingClientRect().top < top);
      let current: string | null = null;
      for (const section of main.querySelectorAll<HTMLElement>('.settings__group')) {
        if (section.getBoundingClientRect().top <= top + 90) current = section.id;
      }
      setActive(current);
    }
    scroll();
    window.addEventListener('scroll', scroll, { passive: true });
    return () => window.removeEventListener('scroll', scroll);
  }, [query.data, search]);

  /** Typing far down the list brings the results up under the search, instead of leaving them out of sight. */
  function searchFor(text: string) {
    setSearch(text);
    const main = mainRef.current;
    if (!main) return;
    const top = parseFloat(getComputedStyle(main).getPropertyValue('--tabs-h')) || 0;
    if (main.getBoundingClientRect().top < top) window.scrollTo({ top: window.scrollY + main.getBoundingClientRect().top - top - 12 });
  }

  // "/" jumps to the search, as in other search boxes.
  useEffect(() => {
    function key(e: KeyboardEvent) {
      const target = e.target as HTMLElement;
      if (e.key === '/' && !['INPUT', 'TEXTAREA', 'SELECT'].includes(target.tagName) && !document.querySelector('dialog[open]')) {
        e.preventDefault();
        searchRef.current?.focus();
      }
    }
    window.addEventListener('keydown', key);
    return () => window.removeEventListener('keydown', key);
  }, []);

  const all = query.data ?? [];
  const groups = groupSettings(all.filter((s) => matches(s, search)));
  const found = groups.reduce((n, g) => n + g.settings.length, 0);
  const scheduled = all.filter((s) => s.scheduled).length;
  // The dialog follows the list, so after saving it shows the new value if it stays open.
  const current = open ? (all.find((s) => s.key === open.key) ?? open) : null;

  return (
    <QueryState loading={query.isPending} error={query.error}>
      <div className="settings">
        <aside className="settings__index" aria-label="Grupos de reglas">
          {groups.map((g) => (
            <a key={g.id} href={`#reglas-${g.id}`} className={active === `reglas-${g.id}` ? 'active' : undefined}>
              {g.name}
              <span>{g.settings.length}</span>
            </a>
          ))}
        </aside>

        <div className="settings__main" ref={mainRef}>
          <div className={`settings__search${stuck ? ' stuck' : ''}`}>
            <input
              ref={searchRef}
              type="search"
              value={search}
              onChange={(e) => searchFor(e.target.value)}
              placeholder="Buscar regla: corte, cupo, GPS, correo…"
              aria-label="Buscar regla"
            />
            <span className="muted">
              {search.trim() ? `${found} de ${all.length} reglas` : `${all.length} reglas`}
              {scheduled > 0 && ` · ${scheduled} con cambio programado`}
            </span>
          </div>

          {groups.length === 0 && (
            <div className="card settings__empty">
              <strong>Ninguna regla coincide con “{search.trim()}”.</strong>
              <button type="button" className="link" onClick={() => searchFor('')}>
                Ver todas
              </button>
            </div>
          )}

          {groups.map((g) => (
            <section key={g.id} id={`reglas-${g.id}`} className="card settings__group">
              <div className="card__header">
                <div>
                  <h2>{g.name}</h2>
                  {g.description && <p className="muted settings__group-description">{g.description}</p>}
                </div>
              </div>
              <ul className="plain-list settings__rows">
                {g.settings.map((s) => (
                  <li key={s.key}>
                    <button type="button" className="setting-row" onClick={() => setOpen(s)} title={s.key}>
                      <span className="setting-row__text">
                        <span className="setting-row__description">{s.description}</span>
                        <span className="setting-row__meta">
                          {s.perRuta && <PerRutaBadge setting={s} rutas={rutas.data ?? []} />}
                          {s.scheduled && (
                            <span className="badge warning">
                              cambia a {displayValue(s.type, s.scheduled.value)} el {formatDateTime(s.scheduled.effectiveFrom)}
                            </span>
                          )}
                          <span className="muted">desde {formatDateTime(s.effectiveFrom)}</span>
                        </span>
                      </span>
                      <SettingValue setting={s} />
                      <span className="setting-row__chevron" aria-hidden="true">
                        ›
                      </span>
                    </button>
                  </li>
                ))}
              </ul>
            </section>
          ))}
        </div>
      </div>
      {current && <ChangeValue setting={current} canEdit={canEdit} onClose={() => setOpen(null)} />}
    </QueryState>
  );
}

/** The value as it reads best for its type: a yes/no pill, the first emails, a short text. */
function SettingValue({ setting: s }: { setting: Setting }) {
  if (s.type === 'Boolean') {
    return <span className={`setting-row__value badge ${s.value === 'true' ? 'success' : ''}`}>{displayValue(s.type, s.value)}</span>;
  }
  if (s.type === 'EmailList') {
    const list = emailList(s.value);
    return (
      <span className="setting-row__value" title={list.join(', ')}>
        {list.length === 0 ? <span className="muted">Nadie</span> : list[0]}
        {list.length > 1 && <span className="muted"> +{list.length - 1}</span>}
      </span>
    );
  }
  const text = displayValue(s.type, s.value);
  return (
    <span className={`setting-row__value${s.type === 'Text' || s.type === 'Coordinate' ? ' long' : ''}`} title={text}>
      {s.type === 'Text' && s.value.trim() === '' ? <span className="muted">{text}</span> : text}
    </span>
  );
}

/** "Por ruta: F 16 · K general": which rutas have their own value (Operación › Rutas) and which use this one. */
function PerRutaBadge({ setting, rutas }: { setting: Setting; rutas: Ruta[] }) {
  const values = rutaValues(setting.key, rutas);
  const own = values.filter((v) => v.value !== null);
  return (
    <span className="badge brand" title="Cada ruta puede tener su propio valor en Operación › Rutas; vacío usa este.">
      {own.length === 0
        ? 'se ajusta por ruta · todas usan este'
        : `por ruta: ${values.map((v) => `${v.ruta.code} ${v.value === null ? 'general' : displayValue(setting.type, v.value)}`).join(' · ')}`}
    </span>
  );
}
