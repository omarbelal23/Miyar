import React, { useState } from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import { useAuth } from './auth';
import { useLanguage } from './i18n';
import { ErrorNote } from './ui';

export default function Login() {
  const { user, ready, signIn } = useAuth();
  const { t, lang, toggle } = useLanguage();
  const location = useLocation();
  const from = (location.state as { from?: string } | null)?.from ?? '/';

  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);

  if (ready && user) return <Navigate to={from} replace />;

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await signIn(email.trim(), password);
    } catch (caught) {
      setError(caught);
      setBusy(false);
    }
  };

  const useDemo = () => {
    setEmail('admin@miyar.local');
    setPassword('Admin@12345');
    setError(null);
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
              <span className="field-label">{t('login.email')}</span>
              <input
                className="input"
                type="email"
                name="email"
                autoComplete="username"
                dir="ltr"
                required
                value={email}
                onChange={(event) => setEmail(event.target.value)}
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

          <div className="demo-box">
            <div className="demo-head">
              <span>{t('login.demo')}</span>
              <span className="tiny muted">{t('login.demoNote')}</span>
            </div>
            <div className="demo-row mono" dir="ltr">
              admin@miyar.local · Admin@12345
            </div>
            <button type="button" className="btn btn-ghost btn-sm" onClick={useDemo}>
              {t('login.useDemo')}
            </button>
          </div>

          <p className="login-foot">
            {t('app.name')} · {t('app.tagline')}
          </p>
        </div>
      </main>
    </div>
  );
}
