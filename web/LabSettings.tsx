import { useCallback, useEffect, useState } from 'react';
import { api } from './client';
import type { LabProfile } from './types';
import { useLanguage } from './i18n';
import { Card, ErrorNote, Loading, Notice, PageHeader } from './ui';

/**
 * The laboratory's own identity: what prints in the LABORATORY DATA block of every certificate.
 *
 * It is one record for the whole lab, not a field per department, because the sheet names the lab
 * that issued it whichever section did the work. The certificate is an English sheet, so the English
 * name and address are what print where they exist; the Arabic ones print where they do not, and a
 * field left empty prints the sheet's placeholder instead of a blank that looks filled in.
 */
const EMPTY: LabProfile = {
  nameAr: '',
  nameEn: '',
  addressAr: '',
  addressEn: '',
  telephones: '',
  faxes: ''
};

export default function LabSettings() {
  const { t } = useLanguage();
  const [draft, setDraft] = useState<LabProfile>(EMPTY);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const profile = await api.getLabProfile();
      setDraft({
        nameAr: profile.nameAr ?? '',
        nameEn: profile.nameEn ?? '',
        addressAr: profile.addressAr ?? '',
        addressEn: profile.addressEn ?? '',
        telephones: profile.telephones ?? '',
        faxes: profile.faxes ?? ''
      });
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const save = async () => {
    setSaving(true);
    setError(null);
    setNotice(null);
    try {
      await api.setLabProfile({
        nameAr: draft.nameAr?.trim() || null,
        nameEn: draft.nameEn?.trim() || null,
        addressAr: draft.addressAr?.trim() || null,
        addressEn: draft.addressEn?.trim() || null,
        telephones: draft.telephones?.trim() || null,
        faxes: draft.faxes?.trim() || null
      });
      setNotice(t('lab.saved'));
      await load();
    } catch (caught) {
      setError(caught);
    } finally {
      setSaving(false);
    }
  };

  const field = (key: keyof LabProfile, label: string, dir?: 'rtl' | 'ltr') => (
    <label className="field">
      <span className="field-label">{label}</span>
      <input
        className="input"
        dir={dir}
        value={(draft[key] as string) ?? ''}
        onChange={(event) => setDraft((current) => ({ ...current, [key]: event.target.value }))}
      />
    </label>
  );

  if (loading) return <Loading />;

  return (
    <>
      <PageHeader title={t('lab.title')} lead={t('lab.lead')} />
      {error ? <ErrorNote error={error} /> : null}
      {notice ? <Notice tone="success">{notice}</Notice> : null}

      <Card>
        <div className="form-grid">
          {field('nameAr', t('lab.nameAr'), 'rtl')}
          {field('nameEn', t('lab.nameEn'), 'ltr')}
          {field('addressAr', t('lab.addressAr'), 'rtl')}
          {field('addressEn', t('lab.addressEn'), 'ltr')}
          {field('telephones', t('lab.telephones'), 'ltr')}
          {field('faxes', t('lab.faxes'), 'ltr')}
        </div>
        <div className="readings-actions">
          <button type="button" className="btn btn-primary" onClick={() => void save()} disabled={saving}>
            {saving ? t('common.saving') : t('action.save')}
          </button>
        </div>
        <p className="tiny muted">{t('lab.hint')}</p>
      </Card>
    </>
  );
}
