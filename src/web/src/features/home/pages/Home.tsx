import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router';
import { useSession } from '../../../shared/session/Session';
import { type MenuScreen, SCREENS } from '../../../app/screens';
import { PageHeader, QueryState } from '../../../shared/components/Page';
import { todayInMexicoCity } from '../../../shared/utils/dates';
import { homeApi, inicioKey } from '../services/homeApi';
import { TuDia } from '../components/TuDia';

const hourInMexicoCity = () =>
  Number(new Intl.DateTimeFormat('en-US', { timeZone: 'America/Mexico_City', hour: 'numeric', hourCycle: 'h23' }).format(new Date()));

function greeting() {
  const hour = hourInMexicoCity();
  return hour < 12 ? 'Buenos días' : hour < 19 ? 'Buenas tardes' : 'Buenas noches';
}

const longDate = new Intl.DateTimeFormat('es-MX', { weekday: 'long', day: 'numeric', month: 'long', timeZone: 'UTC' });

/** Office home: the day's numbers the role can see (from GET /inicio); the screens themselves are in the menu. */
export function Home() {
  const { user, can } = useSession();
  const available = SCREENS.filter((s) => !s.week && can(s.key));
  const inicio = useQuery({ queryKey: inicioKey, queryFn: homeApi.get, refetchInterval: 60_000, enabled: available.length > 0 });

  const firstName = user?.fullName.split(' ')[0] ?? '';
  // "martes, 1 de diciembre" → "Martes, 1 de diciembre".
  const date = longDate.format(new Date(`${inicio.data?.today ?? todayInMexicoCity()}T00:00:00Z`));
  const today = date.charAt(0).toUpperCase() + date.slice(1);

  return (
    <>
      <PageHeader title={`${greeting()}, ${firstName}`} description={today} />
      {inicio.data?.nonWorkingReason && <div className="alert info home-alert">Hoy es día inhábil: {inicio.data.nonWorkingReason}.</div>}

      {available.length === 0 ? (
        <div className="alert info">Tu rol todavía no tiene pantallas disponibles en la web de oficina.</div>
      ) : (
        // The same full-screen loader as the other screens.
        <QueryState loading={inicio.isLoading} error={inicio.error}>
          {inicio.data && <TuDia data={inicio.data} />}
        </QueryState>
      )}
    </>
  );
}

/** A screen the user may see but that has not been built yet. */
export function ComingSoon({ screen }: { screen: MenuScreen }) {
  return (
    <>
      <PageHeader title={screen.name} />
      <div className="card">
        <div className="empty">Esta pantalla se construye en la semana {screen.week} del plan de trabajo.</div>
      </div>
    </>
  );
}

export function NotFound() {
  return (
    <>
      <PageHeader title="No encontrada" />
      <div className="alert">
        Esta dirección no existe o no tienes permiso para verla. <Link to="/">Volver al inicio</Link>
      </div>
    </>
  );
}
