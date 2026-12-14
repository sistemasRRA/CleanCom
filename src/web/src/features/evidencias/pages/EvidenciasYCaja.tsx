import { useState } from 'react';
import { PageHeader } from '../../../shared/components/Page';
import { ChecklistTab } from '../components/ChecklistTab';
import { CortesTab } from '../components/CortesTab';
import { VisitasTab } from '../components/VisitasTab';
import '../evidencias.css';

type Tab = 'visitas' | 'cortes' | 'checklist';

const TABS: { key: Tab; name: string }[] = [
  { key: 'visitas', name: 'Visitas' },
  { key: 'cortes', name: 'Corte de caja' },
  { key: 'checklist', name: 'Checklist' },
];

/**
 * Evidencias y caja (docs/pantallas/oficina/evidencias-y-caja.md): every visit with its photo, ticket and payment of
 * reference, the corte de caja of each chofer and the checklist of each shift. Everything is calculated in the API.
 */
export function EvidenciasYCaja() {
  const [tab, setTab] = useState<Tab>('visitas');
  return (
    <>
      <PageHeader
        title="Evidencias y caja"
        description="Visitas con su foto, ticket y cobro de referencia, el corte de caja de cada chofer y el checklist de cada turno."
      >
        <div className="segmented" role="group" aria-label="Vista">
          {TABS.map((t) => (
            <button key={t.key} type="button" className={`segmented__option${tab === t.key ? ' selected' : ''}`} onClick={() => setTab(t.key)}>
              {t.name}
            </button>
          ))}
        </div>
      </PageHeader>
      {tab === 'visitas' ? <VisitasTab /> : tab === 'cortes' ? <CortesTab /> : <ChecklistTab />}
    </>
  );
}
