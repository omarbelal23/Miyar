import React, { useState } from 'react';
import { api } from './client';
import { useAuth } from './auth';
import { useLanguage } from './i18n';
import { Card, ErrorNote, Field, Notice, PageHeader } from './ui';

export default function Account() {
  const { user } = useAuth();
  const { t, lang, setLang, pick } = useLanguage();

  const [current, setCurrent] = useState('');
  const [next, setNext] = useState('');
  const [confirm, setConfirm] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [mismatch, setMismatch] = useState(false);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    setNotice(null);

    if (next !== confirm) {
      setMismatch(true);
      return;
    }
    setMismatch(false);

    setBusy(true);
    try {
      await api.changePassword({ currentPassword: current, newPassword: next });
      setNotice(t('account.saved'));
      setCurrent('');
      setNext('');
      setConfirm('');
    } catch (caught) {
      setError(caught);
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <PageHeader title={t('account.title')} lead={t('account.lead')} />

      <div className="detail-columns">
        <div className="detail-main">
          <Card title={t('account.title')}>
            <dl className="field-grid">
              <div className="field-row">
                <dt>{t('users.name')}</dt>
                <dd>{user?.fullName}</dd>
              </div>
              <div className="field-row">
                <dt>{t('users.email')}</dt>
                <dd className="mono" dir="ltr">
                  {user?.email}
                </dd>
              </div>
              <div className="field-row">
                <dt>{t('users.role')}</dt>
                <dd>{pick(user?.roleAr, user?.roleEn)}</dd>
              </div>
              <div className="field-row">
                <dt>{t('users.department')}</dt>
                <dd>{pick(user?.departmentNameAr, user?.departmentNameEn)}</dd>
              </div>
            </dl>
          </Card>

          <Card title={t('action.changePassword')}>
            {notice ? <Notice tone="success">{notice}</Notice> : null}
            {error ? <ErrorNote error={error} /> : null}

            <form onSubmit={submit} className="form-grid">
              <Field label={t('account.current')} required>
                <input
                  className="input"
                  type="password"
                  dir="ltr"
                  autoComplete="current-password"
                  value={current}
                  onChange={(event) => setCurrent(event.target.value)}
                  required
                />
              </Field>
              <Field label={t('account.new')} hint={t('users.passwordHint')} required>
                <input
                  className="input"
                  type="password"
                  dir="ltr"
                  autoComplete="new-password"
                  value={next}
                  onChange={(event) => setNext(event.target.value)}
                  required
                />
              </Field>
              <Field label={t('account.confirm')} required>
                <input
                  className="input"
                  type="password"
                  dir="ltr"
                  autoComplete="new-password"
                  value={confirm}
                  onChange={(event) => setConfirm(event.target.value)}
                  required
                />
              </Field>

              {mismatch ? (
                <div className="span-all">
                  <Notice tone="danger">{t('account.mismatch')}</Notice>
                </div>
              ) : null}

              <div className="span-all form-actions">
                <button
                  type="submit"
                  className="btn btn-primary"
                  disabled={busy || !current || next.length < 8}
                >
                  {busy ? t('common.saving') : t('action.changePassword')}
                </button>
              </div>
            </form>
          </Card>
        </div>

        <aside className="detail-side">
          <Card title={t('account.language')}>
            <div className="segmented" role="group" aria-label={t('account.language')}>
              <button
                type="button"
                className={lang === 'ar' ? 'seg is-active' : 'seg'}
                onClick={() => setLang('ar')}
              >
                العربية
              </button>
              <button
                type="button"
                className={lang === 'en' ? 'seg is-active' : 'seg'}
                onClick={() => setLang('en')}
              >
                English
              </button>
            </div>
            <p className="tiny muted">{t('account.languageHint')}</p>
          </Card>
        </aside>
      </div>
    </>
  );
}
