import React, { useCallback, useEffect, useState } from 'react';
import { api } from './client';
import type { Department } from './types';
import { useLanguage } from './i18n';
import { formatNumber } from './format';
import { Card, EmptyState, ErrorNote, Field, Loading, Modal, Notice, PageHeader } from './ui';
import DateField from './DateField';

interface Draft {
  id: number | null;
  nameAr: string;
  nameEn: string;
  code: string;
  isActive: boolean;
  standardName: string;
  standardCert: string;
  standardDue: string;
}

const EMPTY: Draft = {
  id: null,
  nameAr: '',
  nameEn: '',
  code: '',
  isActive: true,
  standardName: '',
  standardCert: '',
  standardDue: ''
};

/** ISO instant -> the yyyy-mm-dd a date input wants, in the lab's own day. */
const dayInput = (value?: string | null) => (value ? value.slice(0, 10) : '');

export default function Departments() {
  const { t, lang, pick } = useLanguage();
  const [items, setItems] = useState<Department[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const [draft, setDraft] = useState<Draft | null>(null);
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState<unknown>(null);

  const [showArchived, setShowArchived] = useState(false);
  const [deactivating, setDeactivating] = useState<Department | null>(null);
  const [busy, setBusy] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setItems(await api.listDepartments(showArchived));
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, [showArchived]);

  useEffect(() => {
    void load();
  }, [load]);

  const openCreate = () => {
    setFormError(null);
    setDraft({ ...EMPTY });
  };

  const openEdit = (department: Department) => {
    setFormError(null);
    setDraft({
      id: department.id,
      nameAr: department.nameAr,
      nameEn: department.nameEn,
      code: department.code,
      isActive: department.isActive,
      standardName: department.referenceStandardName ?? '',
      standardCert: department.referenceStandardCertificate ?? '',
      standardDue: dayInput(department.referenceStandardDueAtUtc)
    });
  };

  const save = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!draft) return;
    setSaving(true);
    setFormError(null);
    try {
      if (draft.id === null) {
        await api.createDepartment({
          nameAr: draft.nameAr.trim(),
          nameEn: draft.nameEn.trim(),
          code: draft.code.trim()
        });
        setNotice(t('action.create'));
      } else {
        await api.updateDepartment(draft.id, {
          nameAr: draft.nameAr.trim(),
          nameEn: draft.nameEn.trim(),
          code: draft.code.trim(),
          isActive: draft.isActive,
          referenceStandardName: draft.standardName.trim() || null,
          referenceStandardCertificate: draft.standardCert.trim() || null,
          referenceStandardDueAtUtc: draft.standardDue ? new Date(`${draft.standardDue}T12:00:00Z`).toISOString() : null
        });
        setNotice(t('action.save'));
      }
      setDraft(null);
      await load();
    } catch (caught) {
      setFormError(caught);
    } finally {
      setSaving(false);
    }
  };

  const archive = async (department: Department) => {
    setBusy(true);
    try {
      await api.archiveDepartment(department.id);
      setNotice(t('dept.archivedNotice'));
      await load();
    } catch (caught) {
      setError(caught);
    } finally {
      setBusy(false);
    }
  };

  const restore = async (department: Department) => {
    setBusy(true);
    try {
      await api.restoreDepartment(department.id);
      setNotice(t('dept.restoredNotice'));
      await load();
    } catch (caught) {
      setError(caught);
    } finally {
      setBusy(false);
    }
  };

  const deactivate = async () => {
    if (!deactivating) return;
    setBusy(true);
    try {
      await api.deactivateDepartment(deactivating.id);
      setDeactivating(null);
      setNotice(t('action.deactivate'));
      await load();
    } catch (caught) {
      setError(caught);
    } finally {
      setBusy(false);
    }
  };

  const draftValid = draft ? draft.nameAr.trim() && draft.nameEn.trim() && draft.code.trim() : false;

  return (
    <>
      <PageHeader
        title={t('dept.title')}
        lead={t('dept.lead')}
        actions={
          <>
            <button
              type="button"
              className={`btn btn-ghost${showArchived ? ' is-on' : ''}`}
              onClick={() => setShowArchived((value) => !value)}
            >
              {showArchived ? t('dept.hideArchived') : t('dept.showArchived')}
            </button>
            <button type="button" className="btn btn-primary" onClick={openCreate}>
              {t('dept.new')}
            </button>
          </>
        }
      />

      {notice ? <Notice tone="success">{notice}</Notice> : null}
      {error ? <ErrorNote error={error} onRetry={() => void load()} /> : null}
      {loading ? <Loading /> : null}

      {!loading && !error ? (
        <Card>
          {items.length === 0 ? (
            <EmptyState title={t('dept.empty')} />
          ) : (
            <div className="table-wrap">
              <table className="table">
                <thead>
                  <tr>
                    <th>{t('dept.title')}</th>
                    <th>{t('dept.code')}</th>
                    <th className="num">{t('dept.equipment')}</th>
                    <th className="num">{t('dept.users')}</th>
                    <th>{t('dept.active')}</th>
                    <th aria-hidden="true" />
                  </tr>
                </thead>
                <tbody>
                  {items.map((department) => (
                    <tr key={department.id}>
                      <td data-label={t('dept.title')}>
                        <span className="cell-strong">{pick(department.nameAr, department.nameEn)}</span>
                        <span className="tiny muted block">
                          {pick(department.nameEn, department.nameAr)}
                        </span>
                      </td>
                      <td data-label={t('dept.code')} className="mono">
                        {department.code}
                      </td>
                      <td data-label={t('dept.equipment')} className="num">
                        {formatNumber(department.equipmentCount, lang)}
                      </td>
                      <td data-label={t('dept.users')} className="num">
                        {formatNumber(department.userCount, lang)}
                      </td>
                      <td data-label={t('dept.active')}>
                        <span className={`pill ${department.isArchived ? 'pill-off' : department.isActive ? 'pill-on' : 'pill-off'}`}>
                          {department.isArchived
                            ? t('dept.archived')
                            : department.isActive
                              ? t('dept.active')
                              : t('dept.inactive')}
                        </span>
                      </td>
                      <td className="cell-actions">
                        {department.isArchived ? (
                          <button
                            type="button"
                            className="btn btn-ghost btn-sm"
                            onClick={() => void restore(department)}
                            disabled={busy}
                          >
                            {t('dept.restore')}
                          </button>
                        ) : (
                          <button type="button" className="btn btn-ghost btn-sm" onClick={() => openEdit(department)}>
                            {t('action.edit')}
                          </button>
                        )}
                        {!department.isArchived && department.isActive ? (
                          <button
                            type="button"
                            className="btn btn-ghost btn-sm"
                            onClick={() => setDeactivating(department)}
                          >
                            {t('action.deactivate')}
                          </button>
                        ) : null}
                        {!department.isArchived && department.equipmentCount === 0 ? (
                          <button
                            type="button"
                            className="btn btn-ghost btn-sm"
                            onClick={() => void archive(department)}
                            disabled={busy}
                          >
                            {t('dept.archive')}
                          </button>
                        ) : null}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </Card>
      ) : null}

      <Modal
        open={draft !== null}
        title={draft?.id ? t('dept.edit') : t('dept.new')}
        onClose={() => setDraft(null)}
        footer={
          <>
            <button type="button" className="btn btn-ghost" onClick={() => setDraft(null)}>
              {t('action.cancel')}
            </button>
            <button type="submit" form="department-form" className="btn btn-primary" disabled={saving || !draftValid}>
              {saving ? t('common.saving') : t('action.save')}
            </button>
          </>
        }
      >
        {draft ? (
          <form id="department-form" onSubmit={save} className="form-grid">
            {formError ? <div className="span-all"><ErrorNote error={formError} /></div> : null}
            <Field label={t('dept.nameAr')} required>
              <input
                className="input"
                dir="rtl"
                value={draft.nameAr}
                onChange={(event) => setDraft({ ...draft, nameAr: event.target.value })}
                required
              />
            </Field>
            <Field label={t('dept.nameEn')} required>
              <input
                className="input"
                dir="ltr"
                value={draft.nameEn}
                onChange={(event) => setDraft({ ...draft, nameEn: event.target.value })}
                required
              />
            </Field>
            <Field label={t('dept.code')} required>
              <input
                className="input mono"
                dir="ltr"
                value={draft.code}
                onChange={(event) => setDraft({ ...draft, code: event.target.value })}
                required
              />
            </Field>
            <Field label={t('dept.standard')}>
              <input
                className="input"
                value={draft.standardName}
                onChange={(event) => setDraft({ ...draft, standardName: event.target.value })}
              />
            </Field>
            <Field label={t('dept.standardCert')}>
              <input
                className="input mono"
                dir="ltr"
                value={draft.standardCert}
                onChange={(event) => setDraft({ ...draft, standardCert: event.target.value })}
              />
            </Field>
            <DateField
              label={t('dept.standardDue')}
              value={draft.standardDue}
              onChange={(value) => setDraft({ ...draft, standardDue: value })}
            />
            <p className="tiny muted span-all">{t('dept.standardHint')}</p>
            {draft.id !== null ? (
              <label className="check-row">
                <input
                  type="checkbox"
                  checked={draft.isActive}
                  onChange={(event) => setDraft({ ...draft, isActive: event.target.checked })}
                />
                <span>{t('dept.active')}</span>
              </label>
            ) : null}
          </form>
        ) : null}
      </Modal>

      <Modal
        open={deactivating !== null}
        title={t('action.deactivate')}
        onClose={() => setDeactivating(null)}
        footer={
          <>
            <button type="button" className="btn btn-ghost" onClick={() => setDeactivating(null)}>
              {t('action.cancel')}
            </button>
            <button type="button" className="btn btn-danger" onClick={() => void deactivate()} disabled={busy}>
              {busy ? t('common.saving') : t('action.deactivate')}
            </button>
          </>
        }
      >
        <p>{t('dept.deactivateWarning')}</p>
        <p className="cell-strong">
          {deactivating ? pick(deactivating.nameAr, deactivating.nameEn) : ''}
        </p>
      </Modal>
    </>
  );
}
