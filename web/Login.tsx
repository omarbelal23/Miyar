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
    <div className="login-screen">
      <div className="login-topbar">
        <button
          type="button"
          className="lang-btn"
          onClick={toggle}
          aria-label={lang === 'ar' ? 'Switch to English' : 'التبديل إلى العربية'}
        >
          {lang === 'ar' ? 'EN' : 'ع'}
        </button>
      </div>

      <div className="login-card">
        <div className="login-brand">
          <span className="brand-ar">معيار</span>
          <span className="brand-en">Miyar</span>
        </div>
        <p className="login-tagline">{t('app.tagline')}</p>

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
      </div>

      <p className="login-foot">
        {t('app.name')} · {t('app.tagline')}
      </p>
    </div>
  );
}
