import React, { useEffect, useState } from 'react';
import { api } from './client';
import { useLanguage } from './i18n';
import { formatDateTime } from './format';
import { Card, ErrorNote, Field, Loading, Notice, PageHeader } from './ui';
import type { SmtpSettings } from './types';

type Security = SmtpSettings['security'];

/**
 * The mail settings, for administrators. The password is write-only: the screen shows whether one
 * is saved, and the only way to prove the whole thing works is the test message, which really sends.
 */
export default function Settings() {
  const { t, lang } = useLanguage();

  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<unknown>(null);

  const [host, setHost] = useState('');
  const [port, setPort] = useState('587');
  const [security, setSecurity] = useState<Security>('StartTls');
  const [userName, setUserName] = useState('');
  const [password, setPassword] = useState('');
  const [fromAddress, setFromAddress] = useState('');
  const [fromName, setFromName] = useState('Miyar');
  const [enabled, setEnabled] = useState(false);
  const [saved, setSaved] = useState<SmtpSettings | null>(null);

  const [saving, setSaving] = useState(false);
  const [saveError, setSaveError] = useState<unknown>(null);
  const [savedNotice, setSavedNotice] = useState(false);

  const [testTo, setTestTo] = useState('');
  const [testing, setTesting] = useState(false);
  const [testError, setTestError] = useState<unknown>(null);
  const [testSent, setTestSent] = useState<string | null>(null);

  const apply = (value: SmtpSettings) => {
    setSaved(value);
    setHost(value.host ?? '');
    setPort(String(value.port ?? 587));
    setSecurity(value.security ?? 'StartTls');
    setUserName(value.userName ?? '');
    setFromAddress(value.fromAddress ?? '');
    setFromName(value.fromName ?? 'Miyar');
    setEnabled(value.enabled);
    setPassword('');
  };

  const load = async () => {
    setLoading(true);
    setLoadError(null);
    try {
      apply(await api.getSmtpSettings());
    } catch (caught) {
      setLoadError(caught);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const save = async (event: React.FormEvent) => {
    event.preventDefault();
    setSaving(true);
    setSaveError(null);
    setSavedNotice(false);
    try {
      const next = await api.updateSmtpSettings({
        host: host.trim(),
        port: Number(port) || 0,
        security,
        userName: userName.trim() ? userName.trim() : null,
        password: password.trim() ? password.trim() : null,
        fromAddress: fromAddress.trim(),
        fromName: fromName.trim() || 'Miyar',
        enabled
      });
      apply(next);
      setSavedNotice(true);
    } catch (caught) {
      setSaveError(caught);
    } finally {
      setSaving(false);
    }
  };

  const sendTest = async (event: React.FormEvent) => {
    event.preventDefault();
    setTesting(true);
    setTestError(null);
    setTestSent(null);
    try {
      const result = await api.sendTestEmail(testTo.trim() ? testTo.trim() : null);
      setTestSent(result.to);
    } catch (caught) {
      setTestError(caught);
    } finally {
      setTesting(false);
    }
  };

  if (loading) {
    return <Loading />;
  }

  if (loadError) {
    return (
      <>
        <PageHeader title={t('settings.title')} lead={t('settings.lead')} />
        <ErrorNote error={loadError} onRetry={() => void load()} />
      </>
    );
  }

  return (
    <>
      <PageHeader title={t('settings.title')} lead={t('settings.lead')} />

      <div className="detail-columns">
        <div className="detail-main">
          <Card
            title={t('settings.connection')}
            actions={
              <span className="muted small" dir="auto">
                {t('settings.updated')}:{' '}
                {saved?.updatedAtUtc ? formatDateTime(saved.updatedAtUtc, lang) : t('settings.never')}
              </span>
            }
          >
            <form className="form-grid" onSubmit={save}>
              <Field label={t('settings.host')} htmlFor="smtp-host" hint={t('settings.hostHint')} required>
                <input
                  id="smtp-host"
                  className="input"
                  dir="ltr"
                  value={host}
                  onChange={(event) => setHost(event.target.value)}
                  placeholder="smtp.gmail.com"
                  autoComplete="off"
                />
              </Field>

              <Field label={t('settings.port')} htmlFor="smtp-port" required>
                <input
                  id="smtp-port"
                  className="input"
                  dir="ltr"
                  inputMode="numeric"
                  value={port}
                  onChange={(event) => setPort(event.target.value.replace(/[^0-9]/g, ''))}
                />
              </Field>

              <Field label={t('settings.security')} htmlFor="smtp-security">
                <select
                  id="smtp-security"
                  className="input"
                  value={security}
                  onChange={(event) => setSecurity(event.target.value as Security)}
                >
                  <option value="StartTls">{t('settings.security.starttls')}</option>
                  <option value="Ssl">{t('settings.security.ssl')}</option>
                  <option value="None">{t('settings.security.none')}</option>
                </select>
              </Field>

              <Field label={t('settings.userName')} htmlFor="smtp-user">
                <input
                  id="smtp-user"
                  className="input"
                  dir="ltr"
                  value={userName}
                  onChange={(event) => setUserName(event.target.value)}
                  autoComplete="off"
                />
              </Field>

              <Field
                label={t('settings.password')}
                htmlFor="smtp-password"
                hint={saved?.hasPassword ? t('settings.passwordSaved') : t('settings.passwordEmpty')}
              >
                <input
                  id="smtp-password"
                  className="input"
                  type="password"
                  dir="ltr"
                  value={password}
                  onChange={(event) => setPassword(event.target.value)}
                  autoComplete="new-password"
                  placeholder={saved?.hasPassword ? '••••••••••••••••' : ''}
                />
              </Field>

              <Field label={t('settings.fromAddress')} htmlFor="smtp-from" required>
                <input
                  id="smtp-from"
                  className="input"
                  type="email"
                  dir="ltr"
                  value={fromAddress}
                  onChange={(event) => setFromAddress(event.target.value)}
                  autoComplete="off"
                />
              </Field>

              <Field label={t('settings.fromName')} htmlFor="smtp-from-name">
                <input
                  id="smtp-from-name"
                  className="input"
                  value={fromName}
                  onChange={(event) => setFromName(event.target.value)}
                  autoComplete="off"
                />
              </Field>

              <div className="field" style={{ gridColumn: '1 / -1' }}>
                <label className="check-row" htmlFor="smtp-enabled" style={{ alignItems: 'flex-start', alignSelf: 'auto', paddingBottom: 0 }}>
                  <input
                    id="smtp-enabled"
                    type="checkbox"
                    checked={enabled}
                    onChange={(event) => setEnabled(event.target.checked)}
                  />
                  <span style={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
                    <strong>{t('settings.enabled')}</strong>
                    <span className="field-hint">{t('settings.enabledHint')}</span>
                  </span>
                </label>
              </div>

              {saveError ? (
                <div style={{ gridColumn: '1 / -1' }}>
                  <ErrorNote error={saveError} />
                </div>
              ) : null}

              {savedNotice ? (
                <div style={{ gridColumn: '1 / -1' }}>
                  <Notice tone="success">{t('settings.saved')}</Notice>
                </div>
              ) : null}

              <div className="form-actions">
                <button type="submit" className="btn btn-primary" disabled={saving}>
                  {saving ? t('common.saving') : t('settings.save')}
                </button>
              </div>
            </form>
          </Card>

          <Card title={t('settings.test')}>
            <form className="form-grid" onSubmit={sendTest}>
              <Field
                label={t('settings.testTo')}
                htmlFor="smtp-test-to"
                hint={t('settings.testToHint')}
              >
                <input
                  id="smtp-test-to"
                  className="input"
                  type="email"
                  dir="ltr"
                  value={testTo}
                  onChange={(event) => setTestTo(event.target.value)}
                  placeholder={fromAddress || 'you@example.com'}
                />
              </Field>

              {testError ? (
                <div style={{ gridColumn: '1 / -1' }}>
                  <ErrorNote error={testError} />
                </div>
              ) : null}

              {testSent ? (
                <div style={{ gridColumn: '1 / -1' }}>
                  <Notice tone="success">{t('settings.testSent').replace('{to}', testSent)}</Notice>
                </div>
              ) : null}

              <div className="form-actions">
                <button type="submit" className="btn" disabled={testing || !host.trim()}>
                  {testing ? t('common.saving') : t('settings.testSend')}
                </button>
              </div>
            </form>
          </Card>
        </div>

        <aside className="detail-side">
          <Card title={t('settings.gmailTitle')}>
            <p className="muted" dir="auto" style={{ margin: 0, lineHeight: 1.7 }}>
              {t('settings.gmailBody')}
            </p>
          </Card>
        </aside>
      </div>
    </>
  );
}
