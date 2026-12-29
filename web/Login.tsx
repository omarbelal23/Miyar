import React, { useState } from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import { useAuth } from './auth';
import { useLanguage } from './i18n';
import { ErrorNote } from './ui';
import { useDemo, useMeta } from './demo';


/**
 * The instrument: a hairline calibration dial with a needle that sweeps the
 * scale and settles, ticks that draw in behind it, and a slow pulse.
 * Everything is transform/opacity on SVG, so it costs one compositor layer.
 */
function Gauge() {
  const ticks = Array.from({ length: 49 }, (_, index) => index);
  return (
    <div className="login-scene" aria-hidden="true">
      <svg className="login-gauge" viewBox="0 0 200 200">
        <defs>
          <linearGradient id="gaugeArc" x1="0" y1="0" x2="1" y2="1">
            <stop offset="0%" stopColor="rgba(233,242,238,.5)" />
            <stop offset="100%" stopColor="rgba(233,242,238,.08)" />
          </linearGradient>
        </defs>

        <circle cx="100" cy="100" r="74" fill="none" stroke="url(#gaugeArc)" strokeWidth="1.2" />
        <circle cx="100" cy="100" r="58" fill="none" stroke="rgba(233,242,238,.10)" strokeWidth="1" />

        <g className="ticks">
          {ticks.map((index) => {
            const major = index % 6 === 0;
            const angle = -120 + index * 5;
            return (
              <g key={index} transform={`rotate(${angle} 100 100)`}>
                <line
                  className="tick"
                  x1="100"
                  y1={major ? 28 : 32}
                  x2="100"
                  y2="38"
                  stroke={major ? 'rgba(233,242,238,.75)' : 'rgba(233,242,238,.3)'}
                  strokeWidth={major ? 1.6 : 0.9}
                  strokeLinecap="round"
                  style={{ animationDelay: `${380 + index * 28}ms` }}
                />
              </g>
            );
          })}
        </g>

        <circle className="pulse" cx="100" cy="100" r="74" fill="none" stroke="rgba(64,224,178,.45)" strokeWidth="1.4" />

        <g className="needle">
          <line x1="100" y1="104" x2="100" y2="42" stroke="rgba(64,224,178,.95)" strokeWidth="2" strokeLinecap="round" />
          <line x1="100" y1="100" x2="100" y2="112" stroke="rgba(233,242,238,.35)" strokeWidth="2" strokeLinecap="round" />
        </g>

        <circle cx="100" cy="100" r="7" fill="#07211d" stroke="rgba(64,224,178,.9)" strokeWidth="1.6" />
        <circle cx="100" cy="100" r="2.4" fill="rgba(64,224,178,.95)" />
      </svg>

    </div>
  );
}


/**
 * The seal: an engraved instrument plate, drawn as hairlines. It is decoration and carries no
 * standard number: the register holds accreditation per certificate, not per laboratory, so a
 * 17025 engraved here would be a claim this system cannot back - on the sign-in screen of a
 * government laboratory, where that number means exactly one thing.
 * The outer scale turns continuously, the needle breathes, so the mark is alive
 * even when the page is at rest. Two transform animations, no filters, no library.
 */
function BrandSeal() {
  const ticks = Array.from({ length: 72 }, (_, index) => index);
  return (
    <svg className="brand-seal" viewBox="0 0 120 120" role="img" aria-label="معيار">
      <defs>
        <radialGradient id="sealPlate" cx="38%" cy="28%" r="78%">
          <stop offset="0%" stopColor="#14705c" />
          <stop offset="58%" stopColor="#0a3b31" />
          <stop offset="100%" stopColor="#041a17" />
        </radialGradient>
        <linearGradient id="sealEdge" x1="0" y1="0" x2="1" y2="1">
          <stop offset="0%" stopColor="rgba(120,240,200,.85)" />
          <stop offset="48%" stopColor="rgba(233,242,238,.18)" />
          <stop offset="100%" stopColor="rgba(120,240,200,.5)" />
        </linearGradient>
      </defs>

      <circle cx="60" cy="60" r="55" fill="rgba(94,234,190,.07)" />

      <g className="seal-rotor">
        {ticks.map((index) => {
          const major = index % 6 === 0;
          return (
            <line
              key={index}
              x1="60"
              y1={major ? 3.5 : 5}
              x2="60"
              y2={major ? 10.5 : 8.5}
              transform={`rotate(${index * 5} 60 60)`}
              stroke={major ? 'rgba(233,242,238,.6)' : 'rgba(233,242,238,.2)'}
              strokeWidth={major ? 1.1 : 0.6}
              strokeLinecap="round"
            />
          );
        })}
      </g>

      <circle cx="60" cy="60" r="45" fill="url(#sealPlate)" stroke="url(#sealEdge)" strokeWidth="1.3" />
      <circle cx="60" cy="60" r="39.5" fill="none" stroke="rgba(233,242,238,.12)" strokeWidth="0.8" />

      <path d="M32.5 71 A 32 32 0 0 1 87.5 71" fill="none" stroke="rgba(94,234,190,.28)" strokeWidth="1.6" strokeLinecap="round" />
      <path d="M60 28 A 32 32 0 0 1 87.5 71" fill="none" stroke="rgba(94,234,190,.75)" strokeWidth="1.6" strokeLinecap="round" />

      <g className="seal-needle">
        <line x1="60" y1="64" x2="60" y2="33" stroke="#63e8bf" strokeWidth="1.9" strokeLinecap="round" />
        <line x1="60" y1="57" x2="60" y2="70" stroke="rgba(233,242,238,.32)" strokeWidth="2.4" strokeLinecap="round" />
      </g>

      <circle cx="60" cy="60" r="4.6" fill="#041a17" stroke="rgba(94,234,190,.9)" strokeWidth="1.3" />
      <circle cx="60" cy="60" r="1.5" fill="rgba(94,234,190,.95)" />
    </svg>
  );
}

export default function Login() {
  const { user, ready, signIn } = useAuth();
  const { t, lang, toggle } = useLanguage();
  const demo = useDemo();
  const meta = useMeta();
  const location = useLocation();
  const from = (location.state as { from?: string } | null)?.from ?? '/';

  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);

  if (ready && user) return <Navigate to={from} replace />;

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await signIn(username.trim(), password);
    } catch (caught) {
      setError(caught);
      setBusy(false);
    }
  };


  return (
    <div className="login-v2">
      {/* The mark is one layout element in one place. Every page inside Miyar opens with this band
          at the top, and the sign-in screen opened with the mark buried in a panel instead - so the
          identity moved when the page did, and a phone lost the four organisation lines first. */}
      <header className="public-bar">
        <span className="brand">
          {meta.logo ? <img className="brand-logo" src="/app/aoi-logo.png" alt="" /> : null}
          <span className="brand-ar">معيار</span>
          <span className="brand-en">Miyar</span>
        </span>
        <button
          type="button"
          className="lang-btn"
          onClick={toggle}
          aria-label={lang === 'ar' ? 'Switch to English' : 'التبديل إلى العربية'}
          title={lang === 'ar' ? 'English' : 'العربية'}
        >
          {lang === 'ar' ? 'EN' : 'ع'}
        </button>
      </header>

      <aside className="login-aside">
        <div className="login-aside-inner">
          {/* Whose laboratory this is, before which system it is: the mark and the four lines
              that name the organisation on every sheet the lab prints. */}
          {meta.nameAr || meta.nameEn ? (
            <div className="org-badge org-badge-text">
              <span className="org-badge-name">
                <b>{lang === 'en' ? meta.nameEn : meta.nameAr}</b>
                {lang === 'en' ? meta.unitsEn : meta.unitsAr}
              </span>
            </div>
          ) : null}
          <div className="login-head">
            <div className="login-mark">
              <span className="ar">معيار</span>
              <span className="en">Miyar</span>
            </div>
            <BrandSeal />
          </div>
          <h2>{t('login.pitch')}</h2>
          <p>{t('login.pitchBody')}</p>
        </div>

        <Gauge />

        <div className="login-facts">
          <div className="login-fact">
            <b>{t('login.fact1')}</b>
            <span>{t('login.fact1Label')}</span>
          </div>
          <div className="login-fact">
            <b>{t('login.fact2')}</b>
            <span>{t('login.fact2Label')}</span>
          </div>
          <div className="login-fact">
            <b>{t('login.fact3')}</b>
            <span>{t('login.fact3Label')}</span>
          </div>
        </div>
      </aside>

      <main className="login-main">
        <div className="login-panel">
          <div className="login-panel-top">
            <span className="tiny muted">{t('app.tagline')}</span>
          </div>

          <h1>{t('login.title')}</h1>
          <p className="page-lead">{t('login.lead')}</p>

          {error ? <ErrorNote error={error} /> : null}

          <form onSubmit={submit} className="login-form">
            <label className="field">
              <span className="field-label">{t('login.username')}</span>
              <input
                className="input"
                type="text"
                name="username"
                autoComplete="username"
                autoCapitalize="none"
                autoCorrect="off"
                spellCheck={false}
                dir="ltr"
                required
                value={username}
                onChange={(event) => setUsername(event.target.value)}
              />
            </label>

            <label className="field">
              <span className="field-label">{t('login.password')}</span>
              <input
                className="input"
                type="password"
                name="password"
                autoComplete="current-password"
                dir="ltr"
                required
                value={password}
                onChange={(event) => setPassword(event.target.value)}
              />
            </label>

            <button className="btn btn-primary btn-block" type="submit" disabled={busy}>
              {busy ? t('common.loading') : t('action.login')}
            </button>
          </form>

          {demo?.enabled ? (
            <div className="demo-card">
              <b>{t('demo.title')}</b>
              <div className="demo-cred" dir="ltr">
                <span dir="ltr">{demo.username}</span>
                <span className="demo-sep">/</span>
                <span dir="ltr">{demo.password}</span>
              </div>
              <p>{(lang === 'en' ? demo.noteEn : demo.noteAr) || t('demo.note')}</p>
            </div>
          ) : null}

          <p className="login-foot">
            {t('app.name')} · {t('app.tagline')}
          </p>
        </div>
      </main>
    </div>
  );
}
