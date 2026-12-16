import { useState, type FormEvent } from 'react';
import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { QueryState } from '../../../shared/components/Page';
import { useNotify } from '../../../shared/components/Toasts';
import { useSession } from '../../../shared/session/Session';
import { copyText } from '../../../shared/utils/format';
import { responderApi } from '../services/responderApi';
import type { LlegamosResult } from '../types/responder';

/** "¿Llegamos?": a CP or colonia, whether it is covered and the next visit, with the answer ready to copy. */
export function LlegamosSearch() {
  const [text, setText] = useState('');
  const [query, setQuery] = useState('');
  const llegamos = useQuery({
    queryKey: ['responder', 'llegamos', query],
    queryFn: () => responderApi.llegamos(query),
    enabled: query.length > 0,
  });

  function submit(e: FormEvent) {
    e.preventDefault();
    setQuery(text.trim());
  }

  return (
    <section className="card">
      <div className="card__body stack">
        <form className="responder__search" onSubmit={submit}>
          <input
            autoFocus
            value={text}
            onChange={(e) => setText(e.target.value)}
            placeholder="CP o colonia"
            aria-label="Código postal o colonia"
            inputMode="search"
          />
          <button type="submit" className="primary" disabled={text.trim().length < 3}>
            Buscar
          </button>
        </form>
        {query && (
          <QueryState loading={llegamos.isPending} error={llegamos.error} inline>
            {llegamos.data && (
              <div className="stack">
                {llegamos.data.results.map((r, i) => (
                  <ResultCard key={`${r.postalCode}-${r.zonaId ?? i}`} result={r} />
                ))}
                {llegamos.data.results.some((r) => r.covered) && <p className="muted responder__note">{llegamos.data.note}</p>}
              </div>
            )}
          </QueryState>
        )}
      </div>
    </section>
  );
}

function ResultCard({ result: r }: { result: LlegamosResult }) {
  const notify = useNotify();
  const canAgendar = useSession().can('agendar', 'edit');

  async function copy() {
    const copied = await copyText(r.text);
    notify(copied ? 'Respuesta copiada.' : 'El navegador no dejó copiar: selecciona el texto de la respuesta.', !copied);
  }

  if (!r.covered) {
    return (
      <div className="responder__result not-covered">
        <div>
          <span className="badge danger">No llegamos</span>
          <p>{r.text}</p>
        </div>
        <div className="actions">
          <button type="button" onClick={copy}>
            Copiar respuesta
          </button>
        </div>
      </div>
    );
  }

  const place = [r.postalCode && `CP ${r.postalCode}`, r.borough, r.zonaCode && `Zona ${r.zonaCode}`].filter(Boolean).join(' · ');
  return (
    <div className="responder__result covered">
      <div className="responder__result-head">
        <span className="badge success">Sí llegamos</span>
        {r.rutaCode && (
          <span className="badge" style={r.rutaColor ? { background: r.rutaColor, color: '#fff' } : undefined}>
            Ruta {r.rutaCode}
          </span>
        )}
      </div>
      <h3>{r.colonias.join(', ')}</h3>
      <p className="muted">{place}</p>
      <dl className="responder__facts">
        <div>
          <dt>Pasamos</dt>
          <dd>{r.visitDays ?? '—'}</dd>
        </div>
        <div>
          <dt>Próxima visita</dt>
          <dd>
            {r.nextLabel ?? 'Sin fecha disponible'}
            {r.otherDays.length > 0 && <span className="muted"> · o {r.otherDays.join(', ')}</span>}
          </dd>
        </div>
      </dl>
      <p className="responder__text">{r.text}</p>
      <div className="actions">
        <button type="button" className="primary" onClick={copy}>
          Copiar respuesta
        </button>
        {canAgendar && (
          <Link to="/agendar" className="button">
            Agendar
          </Link>
        )}
      </div>
    </div>
  );
}
