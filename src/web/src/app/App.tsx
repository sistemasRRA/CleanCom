import { QueryClient } from '@tanstack/react-query';
import { type ComponentType, Suspense } from 'react';
import { Navigate, Route, Routes, useLocation } from 'react-router';
import { ApiError } from '../shared/api/client';
import { useSession } from '../shared/session/Session';
import { ChangePassword, ForgotPassword, ResetPassword, SignIn } from '../features/auth';
import { Layout } from './Layout';
import { ComingSoon, Home, NotFound } from '../features/home';
import { WhatsAppYMetas } from '../features/avisos';
import { SCREENS } from './screens';
import { screen } from './lazyScreen';

// Each screen is loaded when it is opened, not with the app: the first load only brings the menu, the home and
// sign-in. Screens of the same feature share one file (Operación, Usuarios).
const operacion = () => import('../features/operacion');
const Operations = screen(operacion, 'Operations');
const Settings = screen(operacion, 'Settings');
const Rutas = screen(operacion, 'Rutas');
const Zonas = screen(operacion, 'Zonas');
const Lugares = screen(operacion, 'Lugares');
const NonWorkingDays = screen(operacion, 'NonWorkingDays');
const CoveragePage = screen(operacion, 'CoveragePage');
const PostalCodes = screen(operacion, 'PostalCodes');
const OtherCatalogs = screen(operacion, 'OtherCatalogs');
const ChecklistChofer = screen(operacion, 'ChecklistChofer');
const legal = () => import('../features/legal');
const LegalDocuments = screen(legal, 'LegalDocuments');
const AvisoPrivacidadPage = screen(legal, 'AvisoPrivacidadPage');
const TerminosPage = screen(legal, 'TerminosPage');
const EliminarCuentaPage = screen(legal, 'EliminarCuentaPage');

// Pages anyone opens without signing in: the links the app stores ask for and the ones the office sends by WhatsApp.
const PUBLIC_PAGES: Record<string, ComponentType> = {
  '/aviso-de-privacidad': AvisoPrivacidadPage,
  '/terminos-y-condiciones': TerminosPage,
  '/eliminar-cuenta': EliminarCuentaPage,
  // "¿Olvidaste tu contraseña?" of the office: asking for the link, and the page the email link opens.
  '/olvide-contrasena': ForgotPassword,
  '/restablecer-contrasena': ResetPassword,
};
const usuarios = () => import('../features/usuarios');
const Users = screen(usuarios, 'Users');
const UserList = screen(usuarios, 'UserList');
const Operadores = screen(usuarios, 'Operadores');
const RolesPermissions = screen(usuarios, 'RolesPermissions');
const Bitacora = screen(() => import('../features/bitacora'), 'Bitacora');
const Procesos = screen(() => import('../features/procesos'), 'Procesos');
const MiPerfil = screen(() => import('../features/perfil'), 'MiPerfil');
const Agendar = screen(() => import('../features/agenda'), 'Agendar');
const Clientes = screen(() => import('../features/crm'), 'Clientes');
const ParadasFijas = screen(() => import('../features/paradasFijas'), 'ParadasFijas');
const PanelDelDia = screen(() => import('../features/panel'), 'PanelDelDia');
const Unidades = screen(() => import('../features/unidades'), 'Unidades');
const Promociones = screen(() => import('../features/promociones'), 'Promociones');
const Kpis = screen(() => import('../features/kpis'), 'Kpis');
const EvidenciasYCaja = screen(() => import('../features/evidencias'), 'EvidenciasYCaja');
const ClientesYFuentes = screen(() => import('../features/clientesFuentes'), 'ClientesYFuentes');
const VistaDelChofer = screen(() => import('../features/chofer'), 'VistaDelChofer');
const RutasDelDia = screen(() => import('../features/rutas'), 'Rutas');
const Pedidos = screen(() => import('../features/pedidos'), 'Pedidos');
const TicketsEnPlanta = screen(() => import('../features/planta'), 'TicketsEnPlanta');
const ResponderRapido = screen(() => import('../features/responder'), 'ResponderRapido');
const Precios = screen(() => import('../features/precios'), 'Precios');

export const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 30_000,
      // Retrying does not fix a 4xx.
      retry: (attempts, error) => !(error instanceof ApiError && error.status >= 400 && error.status < 500) && attempts < 2,
    },
  },
});

/** Browser paths are user-visible, so they stay in Spanish. */
export function App() {
  const { user, can } = useSession();
  // The general bitácora and the procesos are for SuperUser and Administración (the API checks it again).
  const isAdmin = user?.role === 'SuperUser' || user?.role === 'Administracion';
  const { pathname } = useLocation();
  const Public = PUBLIC_PAGES[pathname.replace(/\/$/, '')];

  if (Public) {
    return (
      <Suspense fallback={null}>
        <Public />
      </Suspense>
    );
  }

  if (!user) return <SignIn />;
  if (user.mustChangePassword) return <ChangePassword />;

  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<Home />} />
        <Route path="mi-perfil" element={<MiPerfil />} />
        {/* Old address: the password is now in Mi perfil. */}
        <Route path="mi-contrasena" element={<Navigate to="/mi-perfil#contrasena" replace />} />

        {can('operacion') && (
          <Route path="operacion" element={<Operations />}>
            <Route index element={<Navigate to="configuracion" replace />} />
            <Route path="configuracion" element={<Settings />} />
            <Route path="rutas" element={<Rutas />} />
            <Route path="zonas" element={<Zonas />} />
            <Route path="lugares" element={<Lugares />} />
            <Route path="dias-inhabiles" element={<NonWorkingDays />} />
            <Route path="cobertura" element={<CoveragePage />} />
            <Route path="codigos-postales" element={<PostalCodes />} />
            <Route path="catalogos" element={<OtherCatalogs />} />
            <Route path="checklist-chofer" element={<ChecklistChofer />} />
            <Route path="documentos-legales" element={<LegalDocuments />} />
          </Route>
        )}

        {can('usuarios') && (
          <Route path="usuarios" element={<Users />}>
            <Route index element={<Navigate to="lista" replace />} />
            <Route path="lista" element={<UserList />} />
            <Route path="operadores" element={<Operadores />} />
            {isAdmin && <Route path="bitacora" element={<Bitacora />} />}
            {isAdmin && <Route path="procesos" element={<Procesos />} />}
          </Route>
        )}

        {can('roles-y-permisos') && <Route path="roles-y-permisos" element={<RolesPermissions />} />}

        {can('agendar') && <Route path="agendar" element={<Agendar />} />}
        {can('clientes-crm') && <Route path="clientes" element={<Clientes />} />}
        {can('paradas-fijas') && <Route path="paradas-fijas" element={<ParadasFijas />} />}
        {can('panel-del-dia') && <Route path="panel-del-dia" element={<PanelDelDia />} />}
        {can('unidades') && <Route path="unidades" element={<Unidades />} />}
        {can('promociones') && <Route path="promociones" element={<Promociones />} />}
        {can('whatsapp-y-metas') && <Route path="whatsapp-y-metas" element={<WhatsAppYMetas />} />}
        {can('vista-del-chofer') && <Route path="vista-del-chofer" element={<VistaDelChofer />} />}
        {can('rutas') && <Route path="rutas" element={<RutasDelDia />} />}
        {can('pedidos') && <Route path="pedidos" element={<Pedidos />} />}
        {can('tickets-en-planta') && <Route path="tickets-en-planta" element={<TicketsEnPlanta />} />}
        {can('kpis') && <Route path="kpis" element={<Kpis />} />}
        {can('evidencias-y-caja') && <Route path="evidencias-y-caja" element={<EvidenciasYCaja />} />}
        {can('clientes-y-fuentes') && <Route path="clientes-y-fuentes" element={<ClientesYFuentes />} />}
        {can('responder-rapido') && <Route path="responder-rapido" element={<ResponderRapido />} />}
        {can('precios') && <Route path="precios" element={<Precios />} />}

        {SCREENS.filter((s) => s.week && can(s.key)).map((s) => (
          <Route key={s.key} path={s.path.slice(1)} element={<ComingSoon screen={s} />} />
        ))}

        <Route path="*" element={<NotFound />} />
      </Route>
    </Routes>
  );
}
