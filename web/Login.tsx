import React, { useState } from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import { useAuth } from './auth';
import { useLanguage } from './i18n';
import { ErrorNote } from './ui';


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
                  style={{ animationDelay: `${260 + index * 22}ms` }}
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

export default function Login() {
  const { user, ready, signIn } = useAuth();
  const { t, lang, toggle } = useLanguage();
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
      <aside className="login-aside">
        <div className="login-aside-inner">
          <div className="login-mark">
            <span className="ar">معيار</span>
            <span className="en">Miyar</span>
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
            <button
              type="button"
              className="lang-btn"
              onClick={toggle}
              aria-label={lang === 'ar' ? 'Switch to English' : 'التبديل إلى العربية'}
            >
              {lang === 'ar' ? 'EN' : 'ع'}
            </button>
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

          <p className="login-foot">
            {t('app.name')} · {t('app.tagline')}
          </p>
        </div>
      </main>
    </div>
  );
}
