import { Suspense, useState } from 'react';
import { NavLink, Outlet, useLocation } from 'react-router';
import { useSession } from '../shared/session/Session';
import { useTheme } from '../shared/theme/Theme';
import { SCREENS } from './screens';
import { Logo } from '../shared/components/Brand';
import { Chevron, ThemeIcon } from './MenuIcons';
import { AvisosOficinaBell } from '../features/avisos';
import { ScreenIcon } from '../shared/components/ScreenIcon';
import { UserAvatar } from '../shared/components/UserAvatar';
import { ScreenFallback } from '../shared/components/Loader';

const COLLAPSED_KEY = 'cleancom.menuCollapsed';

function readCollapsed() {
  try {
    return localStorage.getItem(COLLAPSED_KEY) === '1';
  } catch {
    return false;
  }
}

/** Side menu by permissions and content area. On desktop the menu collapses to a narrow rail. */
export function Layout() {
  const { user, can, logout } = useSession();
  const { theme, toggleTheme } = useTheme();
  const [open, setOpen] = useState(false);
  const [collapsed, setCollapsed] = useState(readCollapsed);
  const location = useLocation();
  const [lastPath, setLastPath] = useState(location.pathname);
  if (lastPath !== location.pathname) {
    // Close the mobile menu after navigating.
    setLastPath(location.pathname);
    setOpen(false);
  }

  function toggleCollapsed() {
    setCollapsed((c) => {
      try {
        localStorage.setItem(COLLAPSED_KEY, c ? '0' : '1');
      } catch {
        // Storage blocked: the choice lasts only for this visit.
      }
      return !c;
    });
  }

  const visible = SCREENS.filter((s) => can(s.key));
  const groups = [...new Set(visible.map((s) => s.group))];
  const toggleLabel = collapsed ? 'Mostrar menú' : 'Ocultar menú';
  const themeLabel = theme === 'dark' ? 'Modo claro' : 'Modo oscuro';

  return (
    <div className={`app${open ? ' menu-open' : ''}${collapsed ? ' menu-collapsed' : ''}`}>
      <nav className="menu" aria-label="Menú principal">
        <div className="menu__top">
          <NavLink to="/" end className="menu__brand" aria-label="CleanCom, inicio">
            <Logo tone="light" className="menu__logo-full" />
            <Logo tone="light" variant="mark" className="menu__logo-mark" />
          </NavLink>
          <button
            type="button"
            className="menu__toggle"
            onClick={toggleCollapsed}
            aria-label={toggleLabel}
            aria-expanded={!collapsed}
            data-tooltip={toggleLabel}
          >
            <Chevron direction={collapsed ? 'right' : 'left'} />
          </button>
        </div>
        <div className="menu__body">
          <NavLink to="/" end className="menu__item" title={collapsed ? 'Inicio' : undefined}>
            <span className="menu__icon">
              <ScreenIcon screen="inicio" size={18} />
            </span>
            <span className="menu__label">Inicio</span>
          </NavLink>
          {groups.map((g) => (
            <div key={g} className="menu__section" role="group" aria-label={g}>
              <div className="menu__group">{g}</div>
              {visible
                .filter((s) => s.group === g)
                .map((s) => (
                  <NavLink
                    key={s.key}
                    to={s.path}
                    className={`menu__item${s.week ? ' pending' : ''}`}
                    // Collapsed, the name is only in the tooltip.
                    title={collapsed ? `${s.name}: ${s.description}` : s.description}
                  >
                    <span className="menu__icon">
                      <ScreenIcon screen={s.key} size={18} />
                    </span>
                    <span className="menu__label">{s.name}</span>
                    {s.week && <span className="menu__week">sem. {s.week}</span>}
                  </NavLink>
                ))}
            </div>
          ))}
        </div>
        <div className="menu__bottom">
          <div className="menu__quick">
            <AvisosOficinaBell />
            <button type="button" className="menu__theme menu__theme--icon" onClick={toggleTheme} aria-label={themeLabel} data-tooltip={themeLabel}>
              <ThemeIcon theme={theme} />
            </button>
          </div>
          <div className="menu__user">
            {/* The whole card opens Mi perfil: photo, data and password. */}
            <NavLink
              to="/mi-perfil"
              className="menu__profile"
              title={collapsed ? `Mi perfil · ${user?.fullName} · ${user?.roleName}` : 'Mi perfil'}
            >
              <UserAvatar size={34} />
              <span className="menu__user-text">
                <span className="menu__user-name">{user?.fullName}</span>
                <span className="menu__user-role">
                  {user?.roleName} · {user?.userName}
                </span>
              </span>
            </NavLink>
            <button type="button" className="menu__icon-button" onClick={() => void logout()} title="Cerrar sesión" aria-label="Cerrar sesión">
              <ScreenIcon screen="salir" size={17} />
            </button>
          </div>
        </div>
      </nav>
      {/* min-width 0: a wide table scrolls inside its card instead of widening the whole page (and pushing the menu). */}
      <div className="app__main">
        <div className="mobile-bar">
          <button type="button" className="small" onClick={() => setOpen((o) => !o)} aria-label="Abrir menú">
            ☰
          </button>
          <Logo tone="dark" className="mobile-bar__logo" />
        </div>
        <main className="content">
          {/* A screen not loaded yet shows the CleanCom loader while its file arrives. */}
          <Suspense fallback={<ScreenFallback />}>
            <Outlet />
          </Suspense>
        </main>
      </div>
    </div>
  );
}
