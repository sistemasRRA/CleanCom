import type { ReactNode } from 'react';
import { Link } from 'react-router';
import { openAvisosOficina } from '../../avisos';
import { useSession } from '../../../shared/session/Session';
import type { Inicio, InicioCupo } from '../types/home';
import { ScreenIcon } from '../../../shared/components/ScreenIcon';

type Tone = 'neutral' | 'good' | 'warn' | 'bad';

type TileProps = {
  icon: string;
  label: string;
  value: ReactNode;
  detail?: ReactNode;
  tone?: Tone;
  action: string;
  to?: string;
  onClick?: () => void;
  /** Takes about twice the width of the others (progress and cupo bars). */
  wide?: boolean;
  children?: ReactNode;
};

/** A number of the day that leads to the screen where it is worked on. */
function Tile({ icon, label, value, detail, tone = 'neutral', action, to, onClick, wide, children }: TileProps) {
  const body = (
    <>
      <span className="home-tile__head">
        <span className="home-tile__icon">
          <ScreenIcon screen={icon} size={18} />
        </span>
        {label}
      </span>
      <span className="home-tile__value">{value}</span>
      {children}
      {detail && <span className="home-tile__detail">{detail}</span>}
      <span className="home-tile__action">{action} →</span>
    </>
  );
  const className = `home-tile tone-${tone}${wide ? ' home-tile--wide' : ''}`;
  return to ? (
    <Link to={to} className={className}>
      {body}
    </Link>
  ) : (
    <button type="button" className={className} onClick={onClick}>
      {body}
    </button>
  );
}

const percent = (part: number, total: number) => (total > 0 ? Math.min(100, Math.round((part / total) * 100)) : 0);

function Bar({ value, tone }: { value: number; tone: Tone }) {
  return (
    <span className={`home-bar tone-${tone}`} role="presentation">
      <span style={{ width: `${value}%` }} />
    </span>
  );
}

function CupoDay({ day }: { day: InicioCupo }) {
  const used = percent(day.occupied, day.cupo);
  const tone: Tone = day.nonWorking ? 'neutral' : used >= 100 ? 'bad' : used >= 85 ? 'warn' : 'good';
  return (
    <span className="home-cupo__day">
      <span className="home-cupo__label">{day.label}</span>
      {day.nonWorking ? (
        <span className="home-cupo__off" title={day.nonWorking}>
          Inhábil
        </span>
      ) : (
        <>
          <Bar value={used} tone={tone} />
          <span className="home-cupo__count">
            {day.occupied}/{day.cupo}
          </span>
        </>
      )}
    </span>
  );
}

const plural = (n: number, one: string, many: string) => `${n} ${n === 1 ? one : many}`;

/** "Tu día": only the blocks the API sends for the user's role. */
export function TuDia({ data }: { data: Inicio }) {
  const { can } = useSession();
  const op = data.operacion;
  const tiles: ReactNode[] = [];

  if (op) {
    const panel = can('panel-del-dia') ? '/panel-del-dia' : '/rutas';
    const done = percent(op.closed, op.paradas);
    tiles.push(
      <Tile
        key="visitas"
        wide
        icon="rutas"
        label="Visitas de hoy"
        value={
          op.paradas > 0 ? (
            <>
              {op.closed}
              <small> / {op.paradas}</small>
            </>
          ) : (
            '—'
          )
        }
        detail={
          op.paradas > 0
            ? `Recolecciones ${op.recolecciones}/${op.recoleccionesPlanned} · Entregas ${op.entregas}/${op.entregasPlanned}`
            : 'Sin paradas programadas hoy.'
        }
        tone={op.paradas > 0 && done === 100 ? 'good' : 'neutral'}
        action={can('panel-del-dia') ? 'Panel del día' : 'Rutas'}
        to={panel}
      >
        {op.paradas > 0 && <Bar value={done} tone={done === 100 ? 'good' : 'neutral'} />}
      </Tile>,
      <Tile
        key="pendientes"
        icon="panel-del-dia"
        label="Por resolver"
        value={op.pending}
        detail={
          op.pending === 0 && op.rutasWithAlerts === 0
            ? 'Todo en orden.'
            : [
                op.pending > 0 && plural(op.pending, 'pendiente de días pasados o de planta', 'pendientes de días pasados o de planta'),
                op.rutasWithAlerts > 0 && plural(op.rutasWithAlerts, 'ruta con alerta', 'rutas con alerta'),
              ]
                .filter(Boolean)
                .join(' · ')
        }
        tone={op.pending > 0 || op.rutasWithAlerts > 0 ? 'warn' : 'good'}
        action={can('panel-del-dia') ? 'Ver pendientes' : 'Ver rutas'}
        to={panel}
      />,
    );
  }

  if (data.cupo) {
    tiles.push(
      <Tile key="cupo" wide icon="agendar" label="Cupo de la agenda" value={null} action="Agendar" to="/agendar">
        <span className="home-cupo">
          {data.cupo.map((d) => (
            <CupoDay key={d.date} day={d} />
          ))}
        </span>
      </Tile>,
    );
  }

  if (data.avisosSinAtender != null) {
    const n = data.avisosSinAtender;
    tiles.push(
      <Tile
        key="avisos"
        icon="avisos"
        label="Avisos de la app"
        value={n}
        detail={n === 0 ? 'Nada sin atender.' : plural(n, 'aviso sin atender', 'avisos sin atender')}
        tone={n > 0 ? 'warn' : 'good'}
        action="Abrir avisos"
        onClick={openAvisosOficina}
      />,
    );
  }

  if (data.llamarHoy != null) {
    tiles.push(
      <Tile
        key="llamar"
        icon="clientes-crm"
        label="Llamar hoy"
        value={data.llamarHoy}
        detail={data.llamarHoy === 0 ? 'Nadie por llamar hoy.' : 'Invitados a los que les toca o están en riesgo.'}
        action="Ir al CRM"
        to="/clientes"
      />,
    );
  }

  if (data.unidadesConPendientes != null) {
    const n = data.unidadesConPendientes;
    tiles.push(
      <Tile
        key="flota"
        icon="unidades"
        label="Flota"
        value={n}
        detail={n === 0 ? 'Ninguna unidad con pendientes.' : plural(n, 'unidad con algo por atender', 'unidades con algo por atender')}
        tone={n > 0 ? 'warn' : 'good'}
        action="Ver unidades"
        to="/unidades"
      />,
    );
  }

  if (data.pedidosEnPlanta != null) {
    tiles.push(
      <Tile
        key="planta"
        icon="tickets-en-planta"
        label="En planta"
        value={data.pedidosEnPlanta}
        detail="Pedidos en planta o listos para entregar."
        action={can('pedidos') ? 'Ver pedidos' : 'Tickets en planta'}
        to={can('pedidos') ? '/pedidos' : '/tickets-en-planta'}
      />,
    );
  }

  if (tiles.length === 0) return null;
  return (
    <section className="home-section" aria-labelledby="home-tu-dia">
      <h2 id="home-tu-dia" className="home-section__title">
        Tu día
      </h2>
      <div className="home-tiles">{tiles}</div>
    </section>
  );
}
