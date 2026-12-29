import React, { useEffect, useRef, useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from './auth';
import { useLanguage } from './i18n';
import { useDemo, useMeta } from './demo';

export default function Layout() {
  const { user, isAdmin, signOut } = useAuth();
  const { t, lang, toggle, pick } = useLanguage();
  const demo = useDemo();
  const meta = useMeta();
  const navigate = useNavigate();
  const location = useLocation();
  const navRef = useRef<HTMLElement | null>(null);
  const [moreOpen, setMoreOpen] = useState(false);

  // On a phone the nav is a horizontal strip narrower than its links, so the tab you are on
  // can sit off-screen. Bring it into view whenever the route changes.
  useEffect(() => {
    const active = navRef.current?.querySelector('.nav-link.is-active');
    active?.scrollIntoView({ block: 'nearest', inline: 'center' });
    setMoreOpen(false);
  }, [location.pathname]);

  // Six links he uses every day, and the rest behind one word on a phone. On a desk the strip
  // holds all ten; on a phone ten labels become a sideways crawl and the sixth is already hidden.
  const links: Array<{ to: string; label: string; end?: boolean }> = [
    { to: '/', label: t('nav.dashboard'), end: true },
    { to: '/equipment', label: t('nav.equipment') },
    { to: '/inspections', label: t('nav.inspections') },
    { to: '/faults', label: t('nav.faults') },
    { to: '/alerts', label: t('nav.alerts') },
    { to: '/reports', label: t('nav.reports') },
    { to: '/forms', label: t('nav.forms') },
  ];

  const moreLinks: Array<{ to: string; label: string }> = [
    ...(isAdmin ? [{ to: '/device-types', label: t('nav.deviceTypes') }] : []),
    ...(isAdmin ? [{ to: '/standards', label: t('nav.standards') }] : []),
    ...(isAdmin ? [{ to: '/departments', label: t('nav.departments') }] : []),
    ...(isAdmin ? [{ to: '/users', label: t('nav.users') }] : []),
    ...(isAdmin ? [{ to: '/audit', label: t('nav.audit') }] : []),
    ...(isAdmin ? [{ to: '/settings/lab', label: t('nav.lab') }] : []),
    ...(isAdmin ? [{ to: '/data', label: t('nav.data') }] : []),
  ];

  // The bar at the bottom of a phone screen: the four he opens every day. Everything else is
  // behind المزيد, so the bar stays four words wide at 360px.
  const phoneLinks = links.filter((link) =>
    ['/', '/equipment', '/inspections', '/alerts'].includes(link.to)
  );

  // المزيد is the phone's overflow: the pages that have a strip link on a desk and no room in the
  // bar, then the administration pages. Before this, التقارير والنماذج had no door at all at phone
  // width: they were in a strip that is hidden there.
  const overflowLinks = links.filter((link) => !phoneLinks.includes(link));
  const menuLinks = [...overflowLinks, ...moreLinks];

  const moreIsActive = menuLinks.some((link) => location.pathname === link.to);

  useEffect(() => {
    if (!moreOpen) return;

    const close = (event: Event) => {
      const target = event.target as HTMLElement | null;
      if (target?.closest('.nav-more') || target?.closest('.nav-more-toggle') || target?.closest('.more-sheet')) return;
      setMoreOpen(false);
    };

    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setMoreOpen(false);
    };

    document.addEventListener('pointerdown', close);
    document.addEventListener('keydown', onKey);

    return () => {
      document.removeEventListener('pointerdown', close);
      document.removeEventListener('keydown', onKey);
    };
  }, [moreOpen]);

  return (
    <div className="shell">
      <header className="app-header">
        <div className="header-inner">
          <div className="header-start">
            {/* The laboratory's own mark, beside the product's name: the sheet it prints and the
                screen it is filled in on should carry the same identity. */}
            <NavLink to="/" className="brand" end>
              {meta.logo ? <img className="brand-logo" src="/app/aoi-logo.png" alt="" /> : null}
              <span className="brand-ar">معيار</span>
              <span className="brand-en">Miyar</span>
              {demo?.enabled ? <span className="demo-badge">{t('demo.badge')}</span> : null}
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

              <span className="nav-more-inline">
                {moreLinks.map((link) => (
                  <NavLink
                    key={link.to}
                    to={link.to}
                    className={({ isActive }) => (isActive ? 'nav-link is-active' : 'nav-link')}
                  >
                    {link.label}
                  </NavLink>
                ))}
              </span>
              {moreLinks.length > 0 ? (
                <button
                  type="button"
                  className={moreIsActive ? 'nav-link nav-more-toggle is-active' : 'nav-link nav-more-toggle'}
                  aria-expanded={moreOpen}
                  aria-haspopup="true"
                  onClick={() => setMoreOpen((open) => !open)}
                >
                  {t('nav.more')}
                  <span className="caret" aria-hidden="true">▾</span>
                </button>
              ) : null}
            </nav>

            {menuLinks.length > 0 ? (
              <div className={moreOpen ? 'nav-more is-open' : 'nav-more'}>
                {menuLinks.map((link) => (
                  <NavLink
                    key={link.to}
                    to={link.to}
                    className={({ isActive }) => (isActive ? 'nav-link is-active' : 'nav-link')}
                  >
                    {link.label}
                  </NavLink>
                ))}
              </div>
            ) : null}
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

      {/* A phone gets a bar at the bottom of the screen instead of the strip in the header: the
          four places he opens every day, and المزيد for the rest, all within reach of a thumb.
          The strip is hidden at this width so there is one navigation, not two. */}
      <nav className="bottom-nav" aria-label={t('nav.main')}>
        {phoneLinks.map((link) => (
          <NavLink
            key={link.to}
            to={link.to}
            end={link.end}
            className={({ isActive }) => (isActive ? 'bottom-link is-active' : 'bottom-link')}
          >
            {link.label}
          </NavLink>
        ))}
        {menuLinks.length > 0 ? (
          <button
            type="button"
            className={moreIsActive || moreOpen ? 'bottom-link is-active' : 'bottom-link'}
            aria-expanded={moreOpen}
            aria-haspopup="true"
            onClick={() => setMoreOpen((open) => !open)}
          >
            {t('nav.more')}
          </button>
        ) : null}
      </nav>

      {/* On a phone المزيد opens here, above the bar that opened it. The header panel cannot serve
          this width: it is absolutely placed under the header, so once the page is scrolled the
          menu opens off the top of the screen and the tap reads as nothing happening. This one is
          fixed to the viewport, sits on top of the bar, and scrolls inside itself when the list is
          taller than the screen. */}
      {menuLinks.length > 0 && moreOpen ? (
        <>
          <div className="more-backdrop" onClick={() => setMoreOpen(false)} />
          <div className="more-sheet" role="menu" aria-label={t('nav.more')}>
            {menuLinks.map((link) => (
              <NavLink
                key={link.to}
                to={link.to}
                role="menuitem"
                className={({ isActive }) => (isActive ? 'sheet-link is-active' : 'sheet-link')}
              >
                {link.label}
              </NavLink>
            ))}
          </div>
        </>
      ) : null}

      {/* The footer carries the organisation the way the header does, so a page printed from the
          app and a page read on screen carry the same four lines. */}
      <footer className="app-footer">
        {meta.nameAr || meta.nameEn ? (
          <span className="footer-org">
            {meta.logo ? <img src="/app/aoi-logo.png" alt="" /> : null}
            <span>
              <b>{lang === 'en' ? meta.nameEn : meta.nameAr}</b> · {lang === 'en' ? meta.unitsEn : meta.unitsAr}
            </span>
          </span>
        ) : null}
        <span>
          {t('app.name')} · {t('app.tagline')}
        </span>
      </footer>
    </div>
  );
}
