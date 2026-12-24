import { lazy, Suspense, useEffect, useRef, useState } from 'react';
import { useSearchParams } from 'react-router';
import { useQuery, useQueryClient } from '@tanstack/react-query';
import { addDays, todayInMexicoCity } from '../../../shared/utils/dates';
import { keys } from '../../../shared/api/queryKeys';
import '../../../shared/api/client';
import { useOperacion } from '../../../shared/api/realtime';
import { LiveBadge } from '../../../shared/components/LiveBadge';
import { PageHeader, QueryState } from '../../../shared/components/Page';
import { RutaCard } from '../components/RutaCard';
import { Loader } from '../../../shared/components/Loader';
import { rutasApi } from '../services/rutasApi';

// Leaflet loads only with the map.
const RoutesMap = lazy(() => import('../../../shared/components/RoutesMap').then((m) => ({ default: m.RoutesMap })));

/**
 * Rutas (docs/pantallas/oficina/rutas.md): the plan of each ruta for a day with chofer, order, estimated times,
 * lunch, return to the base and alerts. Everything is calculated by the API. Live: when anyone saves a change to a ruta of
 * the day shown (another user, Optimizar, the agenda, the chofer's app), the API says so and the screen reloads.
 */
export function Rutas() {
  // ?fecha=yyyy-MM-dd opens that day (from the Panel del día).
  const [params] = useSearchParams();
  const [date, setDate] = useState(() => {
    const fecha = params.get('fecha') ?? '';
    return /^\d{4}-\d{2}-\d{2}$/.test(fecha) ? fecha : todayInMexicoCity();
  });
  const plan = useQuery({
    queryKey: [...keys.rutasDia, date],
    queryFn: () => rutasApi.day({ fecha: date }),
    placeholderData: (previous) => previous,
  });
  const d = plan.data;

  // Several changes together reload once.
  const queryClient = useQueryClient();
  const reloadTimer = useRef<number | undefined>(undefined);
  const status = useOperacion({
    onRutas: (r) => {
      if (!r.dates.includes(date)) return;
      window.clearTimeout(reloadTimer.current);
      reloadTimer.current = window.setTimeout(() => void queryClient.invalidateQueries({ queryKey: [...keys.rutasDia, date] }), 800);
    },
  });
  useEffect(() => () => window.clearTimeout(reloadTimer.current), []);

  return (
    <div className="stack">
      <PageHeader title="Rutas" description="Planeación del día por ruta: chofer, paradas en orden, horas estimadas y regreso a la base.">
        <button type="button" className="small" onClick={() => setDate(addDays(date, -1))}>
          ◀
        </button>
        <input type="date" value={date} onChange={(e) => e.target.value && setDate(e.target.value)} style={{ width: 'auto' }} />
        <button type="button" className="small" onClick={() => setDate(addDays(date, 1))}>
          ▶
        </button>
        <button type="button" className="small" onClick={() => setDate(todayInMexicoCity())}>
          Hoy
        </button>
        <LiveBadge status={status} />
      </PageHeader>
      <QueryState loading={plan.isPending} error={plan.error}>
        {d && (
          <>
            <p className="muted rutas-note">
              <strong className="rutas-day">{d.label}</strong>
              {d.nonWorkingReason && <span className="badge warning">Día inhábil: {d.nonWorkingReason}</span>} {d.estimate}
            </p>
            {/* Side by side on a wide screen (F, K…), one under the other on a narrow one; the map goes below. */}
            <div className="rutas-grid">
              {d.rutas.map((r) => (
                <RutaCard key={r.rutaId} plan={r} date={d.date} baseName={d.baseName} />
              ))}
            </div>
            {d.rutas.length > 0 && (
              <section className="card">
                <div className="card__header">
                  <h2>Mapa</h2>
                  <span className="muted">
                    Los números siguen el orden de visita de cada ruta; las líneas unen las paradas en línea recta, no siguen las calles.
                  </span>
                </div>
                <div className="card__body">
                  <Suspense
                    fallback={
                      <div className="routes-map__canvas">
                        <Loader label="Cargando mapa…" />
                      </div>
                    }
                  >
                    <RoutesMap base={{ name: d.baseName, lat: d.baseLat, lng: d.baseLng }} rutas={d.rutas} />
                  </Suspense>
                </div>
              </section>
            )}
          </>
        )}
      </QueryState>
    </div>
  );
}
