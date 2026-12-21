import { useCallback, useEffect, useState } from 'react';
import { api } from './client';
import type { Department, ReferenceStandard } from './types';
import { useLanguage } from './i18n';
import { formatDate } from './format';
import { Card, EmptyState, ErrorNote, Loading, Notice, PageHeader } from './ui';

/**
 * The lab's reference standards, one record each.
 *
 * A calibration is a chain: the instrument we calibrate is measured against a standard, and that
 * standard was itself calibrated by someone else. The record is what makes the chain followable -
 * its own certificate number, the day that certificate was issued, the organisation that issued it
 * and until when it holds. A field nobody has entered is left blank here and prints on the
 * certificate as "— (يُستكمل)"; nothing is filled in on the lab's behalf.
 */
type Draft = {
  name: string;
  description: string;
  modelType: string;
  serialNumber: string;
  range: string;
  resolution: string;
  uncertainty: string;
  uncertaintyUnit: string;
  accuracy: string;
  accuracyUnit: string;
  certificateNumber: string;
  certificateIssuedAt: string;
  certificateDueAt: string;
  calibratedBy: string;
  calibratorAccreditation: string;
  departmentId: string;
};

const EMPTY: Draft = {
  name: '',
  description: '',
  modelType: '',
  serialNumber: '',
  range: '',
  resolution: '',
  uncertainty: '',
  uncertaintyUnit: '',
  accuracy: '',
  accuracyUnit: '',
  certificateNumber: '',
  certificateIssuedAt: '',
  certificateDueAt: '',
  calibratedBy: '',
  calibratorAccreditation: '',
  departmentId: ''
};

const day = (value: string | null) => (value ? value.slice(0, 10) : '');

export default function Standards() {
  const { t, lang } = useLanguage();
  const [items, setItems] = useState<ReferenceStandard[]>([]);
  const [departments, setDepartments] = useState<Department[]>([]);
  const [draft, setDraft] = useState<Draft>(EMPTY);
  const [editing, setEditing] = useState<number | null>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [list, depts] = await Promise.all([api.listReferenceStandards(), api.listDepartments()]);
      setItems(list);
      setDepartments(depts);
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const set = (key: keyof Draft) => (event: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) =>
    setDraft((current) => ({ ...current, [key]: event.target.value }));

  const startEdit = (row: ReferenceStandard) => {
    setEditing(row.id);
    setNotice(null);
    setDraft({
      name: row.name,
      description: row.description ?? '',
      modelType: row.modelType ?? '',
      serialNumber: row.serialNumber ?? '',
      range: row.range ?? '',
      resolution: row.resolution ?? '',
      uncertainty: row.uncertainty === null ? '' : String(row.uncertainty),
      uncertaintyUnit: row.uncertaintyUnit ?? '',
      accuracy: row.accuracy === null ? '' : String(row.accuracy),
      accuracyUnit: row.accuracyUnit ?? '',
      certificateNumber: row.certificateNumber ?? '',
      certificateIssuedAt: day(row.certificateIssuedAtUtc),
      certificateDueAt: day(row.certificateDueAtUtc),
      calibratedBy: row.calibratedBy ?? '',
      calibratorAccreditation: row.calibratorAccreditation ?? '',
      departmentId: row.departmentId === null ? '' : String(row.departmentId)
    });
  };

  const save = async () => {
    setSaving(true);
    setError(null);
    setNotice(null);
    try {
      const body = {
        name: draft.name,
        description: draft.description || null,
        modelType: draft.modelType || null,
        serialNumber: draft.serialNumber || null,
        range: draft.range || null,
        resolution: draft.resolution || null,
        uncertainty: draft.uncertainty ? Number(draft.uncertainty) : null,
        uncertaintyUnit: draft.uncertaintyUnit || null,
        accuracy: draft.accuracy ? Number(draft.accuracy) : null,
        accuracyUnit: draft.accuracyUnit || null,
        certificateNumber: draft.certificateNumber || null,
        certificateIssuedAtUtc: draft.certificateIssuedAt ? `${draft.certificateIssuedAt}T00:00:00Z` : null,
        certificateDueAtUtc: draft.certificateDueAt ? `${draft.certificateDueAt}T00:00:00Z` : null,
        calibratedBy: draft.calibratedBy || null,
        calibratorAccreditation: draft.calibratorAccreditation || null,
        departmentId: draft.departmentId ? Number(draft.departmentId) : null
      };
      await api.saveReferenceStandard(body, editing ?? undefined);
      setNotice(editing ? t('standards.saved') : t('standards.created'));
      setDraft(EMPTY);
      setEditing(null);
      await load();
    } catch (caught) {
      setError(caught);
    } finally {
      setSaving(false);
    }
  };

  const field = (key: keyof Draft, label: string, type = 'text') => (
    <label className="field">
      <span className="field-label">{label}</span>
      <input className="input" type={type} value={draft[key]} onChange={set(key)} />
    </label>
  );

  return (
    <div className="page">
      <PageHeader title={t('standards.title')} lead={t('standards.lead')} />

      <Card title={editing ? t('standards.edit') : t('standards.add')}>
        <div className="form-grid">
          {field('name', t('standards.name'))}
          {field('description', t('standards.description'))}
          {field('modelType', t('standards.model'))}
          {field('serialNumber', t('standards.serial'))}
          {field('range', t('standards.range'))}
          {field('resolution', t('standards.resolution'))}
          {field('uncertainty', t('standards.uncertainty'), 'number')}
          {field('uncertaintyUnit', t('standards.uncertaintyUnit'))}
          {field('accuracy', t('standards.accuracy'), 'number')}
          {field('accuracyUnit', t('standards.accuracyUnit'))}
          {field('certificateNumber', t('standards.certificate'))}
          {field('certificateIssuedAt', t('standards.issued'), 'date')}
          {field('certificateDueAt', t('standards.validUntil'), 'date')}
          {field('calibratedBy', t('standards.calibratedBy'))}
          {field('calibratorAccreditation', t('standards.accreditation'))}
          <label className="field">
            <span className="field-label">{t('standards.department')}</span>
            <select className="input" value={draft.departmentId} onChange={set('departmentId')}>
              <option value="">{t('standards.noDepartment')}</option>
              {departments.map((department) => (
                <option key={department.id} value={department.id}>
                  {department.nameAr}
                </option>
              ))}
            </select>
          </label>
        </div>
        <div className="wiz-actions">
          <button type="button" className="btn btn-primary" disabled={saving || !draft.name.trim()} onClick={() => void save()}>
            {saving ? t('common.saving') : t('common.save')}
          </button>
          {editing ? (
            <button
              type="button"
              className="btn btn-ghost"
              onClick={() => {
                setEditing(null);
                setDraft(EMPTY);
              }}
            >
              {t('common.cancel')}
            </button>
          ) : null}
        </div>
        {error ? <ErrorNote error={error} /> : null}
        {notice ? <Notice tone="success">{notice}</Notice> : null}
      </Card>

      <Card title={t('standards.list')}>
        {loading ? (
          <Loading />
        ) : items.length === 0 ? (
          <EmptyState title={t('standards.empty')} />
        ) : (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th>{t('standards.name')}</th>
                  <th>{t('standards.certificate')}</th>
                  <th>{t('standards.calibratedBy')}</th>
                  <th>{t('standards.validUntil')}</th>
                  <th>{t('standards.department')}</th>
                  <th />
                </tr>
              </thead>
              <tbody>
                {items.map((row) => (
                  <tr key={row.id}>
                    <td>{row.name}</td>
                    <td className="mono">{row.certificateNumber ?? '— (يُستكمل)'}</td>
                    <td>{row.calibratedBy ?? '— (يُستكمل)'}</td>
                    <td className="mono">{row.certificateDueAtUtc ? formatDate(row.certificateDueAtUtc, lang) : '— (يُستكمل)'}</td>
                    <td>{row.departmentNameAr ?? '—'}</td>
                    <td className="cell-actions">
                      <button type="button" className="btn btn-ghost btn-sm" onClick={() => startEdit(row)}>
                        {t('common.edit')}
                      </button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </Card>
    </div>
  );
}
