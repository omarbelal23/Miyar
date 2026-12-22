import React, { useCallback, useEffect, useState } from 'react';
import { api } from './client';
import type { DeviceType } from './types';
import { useLanguage } from './i18n';
import { formatNumber } from './format';
import { Card, EmptyState, ErrorNote, Loading, Notice, PageHeader } from './ui';

/**
 * The acceptance percentage belongs to a kind of device, not to a device. The register already
 * names a type on every device, so this screen is the whole job: eight rows, one figure each.
 */
export default function DeviceTypes() {
  const { t, lang, pick } = useLanguage();
  const [items, setItems] = useState<DeviceType[]>([]);
  const [drafts, setDrafts] = useState<Record<string, string>>({});
  const [english, setEnglish] = useState<Record<string, string>>({});
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [savingKey, setSavingKey] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const list = await api.listDeviceTypes();
      setItems(list);
      setDrafts(
        Object.fromEntries(
          list.map((row) => [
            row.name,
            row.acceptancePercentFs === null || row.acceptancePercentFs === undefined ? '' : String(row.acceptancePercentFs)
          ])
        )
      );
      setEnglish(Object.fromEntries(list.map((row) => [row.name, row.englishName ?? ''])));
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const save = async (row: DeviceType) => {
    setSavingKey(row.name);
    setError(null);
    setNotice(null);
    try {
      const raw = (drafts[row.name] ?? '').trim();
      const englishName = (english[row.name] ?? '').trim();
      await api.setDeviceType({
        name: row.name,
        acceptancePercentFs: raw === '' ? null : Number(raw),
        englishName: englishName === '' ? null : englishName
      });
      setNotice(t('types.saved'));
      await load();
    } catch (caught) {
      setError(caught);
    } finally {
      setSavingKey(null);
    }
  };

  if (loading) return <Loading />;

  return (
    <>
      <PageHeader title={t('types.title')} lead={t('types.lead')} />
      {error ? <ErrorNote error={error} /> : null}
      {notice ? <Notice tone="success">{notice}</Notice> : null}

      <Card>
        {items.length === 0 ? (
          <EmptyState title={t('types.empty')} />
        ) : (
          <table className="table">
            <thead>
              <tr>
                <th>{t('types.name')}</th>
                <th className="num">{t('types.devices')}</th>
                <th>{t('types.percent')}</th>
                <th>{t('types.english')}</th>
                <th />
              </tr>
            </thead>
            <tbody>
              {items.map((row) => (
                <tr key={row.name}>
                  <td data-label={t('types.name')}>{pick(row.displayName, row.displayName)}</td>
                  <td data-label={t('types.devices')} className="num">
                    {formatNumber(row.deviceCount, lang)}
                  </td>
                  <td data-label={t('types.percent')}>
                    <input
                      className="input mono"
                      dir="ltr"
                      inputMode="decimal"
                      placeholder="— (يُستكمل)"
                      value={drafts[row.name] ?? ''}
                      onChange={(event) => setDrafts((current) => ({ ...current, [row.name]: event.target.value }))}
                    />
                  </td>
                  <td data-label={t('types.english')}>
                    <input
                      className="input"
                      dir="ltr"
                      placeholder="— (to be completed)"
                      value={english[row.name] ?? ''}
                      onChange={(event) => setEnglish((current) => ({ ...current, [row.name]: event.target.value }))}
                    />
                  </td>
                  <td>
                    <button
                      type="button"
                      className="btn btn-ghost btn-sm"
                      onClick={() => void save(row)}
                      disabled={savingKey === row.name}
                    >
                      {savingKey === row.name ? t('common.saving') : t('action.save')}
                    </button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
        <p className="tiny muted">{t('types.hint')}</p>
        <p className="tiny muted">{t('types.hintEnglish')}</p>
      </Card>
    </>
  );
}
