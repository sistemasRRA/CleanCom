import type { ReactNode } from 'react';
import { Link } from 'react-router';
import { useQuery } from '@tanstack/react-query';
import { Logo } from '../../../shared/components/Brand';
import { QueryState } from '../../../shared/components/Page';
import { LegalText } from '../components/LegalText';
import { legalApi } from '../services/legalApi';
import { LEGAL_TYPES } from '../types/legal';

/**
 * Public pages, without session: the links the app stores ask for (privacy policy and account deletion) and the ones
 * the office sends by WhatsApp. Paths: /aviso-de-privacidad, /terminos-y-condiciones and /eliminar-cuenta.
 */
function PublicPage({ children }: { children: ReactNode }) {
  return (
    <main className="legal-page">
      <header>
        <Logo className="legal-page__logo" />
      </header>
      <div className="card">
        <div className="card__body">{children}</div>
      </div>
      <footer className="muted">
        {LEGAL_TYPES.map((t) => (
          <Link key={t.slug} to={`/${t.slug}`}>
            {t.name}
          </Link>
        ))}
        <Link to="/eliminar-cuenta">Eliminar mi cuenta</Link>
      </footer>
    </main>
  );
}

function LegalDocumentPage({ slug }: { slug: string }) {
  const doc = useQuery({ queryKey: ['legal', slug], queryFn: () => legalApi.current(slug) });
  return (
    <PublicPage>
      <QueryState loading={doc.isLoading} error={doc.error} inline>
        {doc.data && (
          <>
            <LegalText body={doc.data.body} />
            <p className="muted small">
              Versión {doc.data.version} · publicada el {new Date(doc.data.publishedAt).toLocaleDateString('es-MX', { dateStyle: 'long' })}
            </p>
          </>
        )}
      </QueryState>
    </PublicPage>
  );
}

export function AvisoPrivacidadPage() {
  return <LegalDocumentPage slug="aviso-de-privacidad" />;
}

export function TerminosPage() {
  return <LegalDocumentPage slug="terminos-y-condiciones" />;
}

/** How to delete a CleanCom account and what is kept (Google Play asks for this page outside the app). */
export function EliminarCuentaPage() {
  return (
    <PublicPage>
      <article className="legal-text">
        <h1>Eliminar tu cuenta de CleanCom</h1>
        <p>Puedes eliminar tu cuenta de la app de CleanCom cuando quieras.</p>
        <h2>Desde la app</h2>
        <ul>
          <li>Abre la app de CleanCom y entra con tu celular.</li>
          <li>Ve a Mi cuenta y toca Eliminar mi cuenta.</li>
          <li>Confirma. Tu sesión se cierra y ya no podrás entrar con esa cuenta.</li>
        </ul>
        <p>Si tienes un pedido en curso, primero tiene que entregarse (o cancelarse).</p>
        <h2>Sin la app</h2>
        <p>
          Escríbenos al correo o al teléfono para derechos de privacidad que aparecen en el <Link to="/aviso-de-privacidad">Aviso de privacidad</Link>
          , desde el celular con el que usas CleanCom, y pide la eliminación de tu cuenta.
        </p>
        <h2>Qué se borra y qué se conserva</h2>
        <ul>
          <li>Se borran tu nombre, teléfonos, correo, direcciones, ubicación en el mapa, PIN y notas.</li>
          <li>
            Se conservan tus pedidos y tickets, sin datos que te identifiquen, el tiempo que piden las leyes fiscales y contables (ver el Aviso de
            privacidad).
          </li>
        </ul>
      </article>
    </PublicPage>
  );
}
