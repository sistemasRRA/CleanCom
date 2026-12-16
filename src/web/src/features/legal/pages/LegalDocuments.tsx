import { useState } from 'react';
import { useQuery } from '@tanstack/react-query';
import { keys } from '../../../shared/api/queryKeys';
import { QueryState } from '../../../shared/components/Page';
import { Checkbox, Field } from '../../../shared/components/Form';
import { useSave } from '../../../shared/hooks/useSave';
import { useSession } from '../../../shared/session/Session';
import { LegalText } from '../components/LegalText';
import { legalApi } from '../services/legalApi';
import { LEGAL_TYPES, type LegalDocument, type LegalDocumentType } from '../types/legal';

const date = (iso: string) => new Date(iso).toLocaleDateString('es-MX', { dateStyle: 'medium' });

/**
 * Operación › Documentos legales (docs/03-reglas-de-negocio.md, Documentos legales): the aviso de privacidad and the
 * términos y condiciones the invitado app and the public pages show. A change is published as a new version; the
 * earlier ones stay. "Pedir que lo acepten otra vez" makes the app ask every invitado to accept it when they open it.
 */
export function LegalDocuments() {
  const canEdit = useSession().can('operacion', 'edit');
  const docs = useQuery({ queryKey: keys.legal, queryFn: legalApi.list });
  const [type, setType] = useState<LegalDocumentType>('AvisoPrivacidad');
  const [draft, setDraft] = useState<{ title: string; body: string; askAgain: boolean } | null>(null);
  const [viewing, setViewing] = useState<LegalDocument | null>(null);
  const publish = useSave(legalApi.publish, { refetch: [keys.legal], message: 'Nueva versión publicada.', onDone: () => setDraft(null) });

  const versions = (docs.data ?? []).filter((d) => d.type === type);
  const current = versions[0];
  const shown = viewing && viewing.type === type ? viewing : current;
  const slug = LEGAL_TYPES.find((t) => t.type === type)!.slug;

  return (
    <div className="stack">
      <nav className="tabs">
        {LEGAL_TYPES.map((t) => (
          <button
            key={t.type}
            type="button"
            className={t.type === type ? 'selected' : undefined}
            onClick={() => {
              setType(t.type);
              setDraft(null);
              setViewing(null);
            }}
          >
            {t.name}
          </button>
        ))}
      </nav>

      <QueryState loading={docs.isLoading} error={docs.error}>
        <section className="card">
          <div className="card__header">
            <h2>{current ? `Versión ${current.version} vigente` : 'Sin publicar'}</h2>
            <div className="actions">
              <a className="button" href={`/${slug}`} target="_blank" rel="noreferrer">
                Ver página pública
              </a>
              {canEdit && !draft && (
                <button
                  type="button"
                  className="primary"
                  onClick={() => setDraft({ title: current?.title ?? '', body: current?.body ?? '', askAgain: false })}
                >
                  Publicar nueva versión
                </button>
              )}
            </div>
          </div>
          <div className="card__body">
            <p className="muted">
              La app del invitado y la página pública <code>/{slug}</code> muestran la versión vigente. El texto admite: <code># título</code>,{' '}
              <code>## sección</code>, <code>- viñeta</code> y una línea en blanco entre párrafos.
            </p>

            {draft ? (
              <form
                className="legal-editor"
                onSubmit={(e) => {
                  e.preventDefault();
                  publish.mutate({ type, title: draft.title, body: draft.body, askAgain: draft.askAgain });
                }}
              >
                <Field label="Título">
                  <input value={draft.title} maxLength={150} onChange={(e) => setDraft({ ...draft, title: e.target.value })} required />
                </Field>
                <div className="legal-editor__panes">
                  <Field label="Texto">
                    <textarea value={draft.body} rows={24} onChange={(e) => setDraft({ ...draft, body: e.target.value })} required />
                  </Field>
                  <div>
                    <span className="muted small">Vista previa</span>
                    <div className="legal-editor__preview">
                      <LegalText body={draft.body} />
                    </div>
                  </div>
                </div>
                <Checkbox checked={draft.askAgain} onChange={(askAgain) => setDraft({ ...draft, askAgain })}>
                  Pedir que lo acepten otra vez (el cambio es importante: nuevos datos, finalidades o condiciones). Para corregir una errata, déjalo
                  sin marcar.
                </Checkbox>
                {publish.error && <div className="alert error">{publish.error.message}</div>}
                <div className="actions">
                  <button type="button" onClick={() => setDraft(null)}>
                    Cancelar
                  </button>
                  <button type="submit" className="primary" disabled={publish.isPending}>
                    Publicar versión {(current?.version ?? 0) + 1}
                  </button>
                </div>
              </form>
            ) : (
              shown && (
                <div className="legal-editor__preview">
                  <LegalText body={shown.body} />
                </div>
              )
            )}
          </div>
        </section>

        {versions.length > 0 && (
          <section className="card">
            <div className="card__header">
              <h2>Versiones</h2>
            </div>
            <table>
              <thead>
                <tr>
                  <th>Versión</th>
                  <th>Título</th>
                  <th>Publicada</th>
                  <th>Pidió aceptarla otra vez</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {versions.map((v) => (
                  <tr key={v.id}>
                    <td>
                      {v.version} {v.id === current?.id && <span className="badge success">Vigente</span>}
                    </td>
                    <td>{v.title}</td>
                    <td>{date(v.publishedAt)}</td>
                    <td>{v.version === 1 ? 'Primera versión' : v.askAgain ? 'Sí' : 'No'}</td>
                    <td>
                      <button type="button" className="link" onClick={() => setViewing(v)} disabled={!!draft}>
                        Ver
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </section>
        )}
      </QueryState>
    </div>
  );
}
