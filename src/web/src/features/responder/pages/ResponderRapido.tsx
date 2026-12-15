import { useSearchParams } from 'react-router';
import { PageHeader } from '../../../shared/components/Page';
import { Cotizador } from '../components/Cotizador';
import { LlegamosSearch } from '../components/LlegamosSearch';
import { TABS, type ResponderTab } from '../types/responder';

/** Answers for the invitado who writes or calls: whether we reach their address and how much it costs. */
export function ResponderRapido() {
  const [params, setParams] = useSearchParams();
  const tab: ResponderTab = params.get('tab') === 'precios' ? 'precios' : 'llegamos';

  return (
    <div className="stack responder">
      <PageHeader
        title="Responder rápido"
        description="Para contestar por teléfono o WhatsApp: si llegamos a una colonia, cuándo pasamos y cuánto cuesta."
      />
      <div className="segmented">
        {TABS.map((t) => (
          <button
            key={t.key}
            type="button"
            className={`segmented__option${tab === t.key ? ' selected' : ''}`}
            onClick={() => setParams(t.key === 'llegamos' ? {} : { tab: t.key }, { replace: true })}
          >
            {t.name}
          </button>
        ))}
      </div>
      {tab === 'llegamos' ? <LlegamosSearch /> : <Cotizador />}
    </div>
  );
}
