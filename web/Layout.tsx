import React, { useEffect, useRef } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from './auth';
import { useLanguage } from './i18n';

export default function Layout() {
  const { user, isAdmin, signOut } = useAuth();
  const { t, lang, toggle, pick } = useLanguage();
  const navigate = useNavigate();
  const location = useLocation();
  const navRef = useRef<HTMLElement | null>(null);

  // On a phone the nav is a horizontal strip narrower than its links, so the tab you are on
  // can sit off-screen. Bring it into view whenever the route changes.
  useEffect(() => {
    const active = navRef.current?.querySelector('.nav-link.is-active');
    active?.scrollIntoView({ block: 'nearest', inline: 'center' });
  }, [location.pathname]);

  const links: Array<{ to: string; label: string; end?: boolean }> = [
    { to: '/', label: t('nav.dashboard'), end: true },
    { to: '/equipment', label: t('nav.equipment') },
    { to: '/inspections', label: t('nav.inspections') },
    { to: '/faults', label: t('nav.faults') },
    { to: '/alerts', label: t('nav.alerts') },
    { to: '/reports', label: t('nav.reports') },
    ...(isAdmin ? [{ to: '/data', label: t('nav.data') }] : []),
    ...(isAdmin ? [{ to: '/departments', label: t('nav.departments') }] : []),
    ...(isAdmin ? [{ to: '/users', label: t('nav.users') }] : []),
    ...(isAdmin ? [{ to: '/audit', label: t('nav.audit') }] : []),
  ];

  return (
    <div className="shell">
      <header className="app-header">
        <div className="header-inner">
          <div className="header-start">
            <NavLink to="/" className="brand" end>
              <span className="brand-ar">معيار</span>
              <span className="brand-en">Miyar</span>
            </NavLink>
            <nav className="nav" aria-label="main" ref={navRef}>
              {links.map((link) => (
                <NavLink
                  key={link.to}
                  to={link.to}
                  end={link.end}
                  className={({ isActive }) => (isActive ? 'nav-link is-active' : 'nav-link')}
                >
                  {link.label}
                </NavLink>
              ))}
            </nav>
          </div>

          <div className="header-end">
            <button
              type="button"
              className="lang-btn"
              onClick={toggle}
              aria-label={lang === 'ar' ? 'Switch to English' : 'التبديل إلى العربية'}
              title={lang === 'ar' ? 'English' : 'العربية'}
            >
              {lang === 'ar' ? 'EN' : 'ع'}
            </button>

            <NavLink to="/account" className="user-chip" title={t('nav.account')}>
              <span className="user-name">{user?.fullName}</span>
              <span className="user-meta">
                {pick(user?.roleAr, user?.roleEn)}
                {user?.departmentNameAr || user?.departmentNameEn
                  ? ` · ${pick(user?.departmentNameAr, user?.departmentNameEn)}`
                  : ''}
              </span>
            </NavLink>

            <button
              type="button"
              className="btn btn-ghost btn-sm"
              onClick={() => {
                signOut();
                navigate('/login', { replace: true });
              }}
            >
              {t('action.logout')}
            </button>
          </div>
        </div>
      </header>

      <main className="app-main">
        <Outlet />
      </main>

      <footer className="app-footer">
        <span>
          {t('app.name')} · {t('app.tagline')}
        </span>
      </footer>
    </div>
  );
}
