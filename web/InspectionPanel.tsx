import React, { useCallback, useEffect, useState } from 'react';
import { api } from './client';
import type { Inspection } from './types';
import { useLanguage } from './i18n';
import { downloadBlob, formatDate } from './format';
import { ErrorNote, Field, Loading, Modal, Notice } from './ui';

/**
 * The inspection history of one device, plus the form that records a new one. The rules live
 * on the server (a pass recalibrates, a fail takes the device out of service), so this panel
 * only collects what a technician types and reports what came back.
 */
export default function InspectionPanel({
  equipmentId,
  defaultValidityDays,
  onRecorded
}: {
  equipmentId: number;
  defaultValidityDays: number;
  onRecorded?: () => void;
}) {
  const { t, lang } = useLanguage();
  const [rows, setRows] = useState<Inspection[] | null>(null);
  const [error, setError] = useState<unknown>(null);
  const [open, setOpen] = useState(false);
  const [busy, setBusy] = useState(false);
  const [formError, setFormError] = useState<unknown>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const [passed, setPassed] = useState(true);
  const [validityDays, setValidityDays] = useState(defaultValidityDays);
  const [notes, setNotes] = useState('');
  const [inspectedAt, setInspectedAt] = useState(() => new Date().toISOString().slice(0, 10));

  const load = useCallback(async () => {
    setError(null);
    try {
      const page = await api.listInspections({ equipmentId, page: 1, pageSize: 20 });
      setRows(page.items);
    } catch (caught) {
      setError(caught);
    }
  }, [equipmentId]);

  useEffect(() => {
    void load();
  }, [load]);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setBusy(true);
    setFormError(null);
    try {
      const created = await api.createInspection({
        equipmentId,
        passed,
        validityDays,
        notes: notes.trim() ? notes.trim() : null,
        inspectedAtUtc: inspectedAt ? new Date(`${inspectedAt}T12:00:00Z`).toISOString() : null
      });
      setOpen(false);
      setNotes('');
      setNotice(`${t('inspection.recorded')} · ${created.certificateNumber}`);
      await load();
      onRecorded?.();
    } catch (caught) {
      setFormError(caught);
    } finally {
      setBusy(false);
    }
  };

  return (
    <section className="card">
      <header className="card-head">
        <h2>{t('inspection.history')}</h2>
        <div className="card-actions">
          <button type="button" className="btn btn-primary btn-sm" onClick={() => setOpen(true)}>
            {t('inspection.record')}
          </button>
        </div>
      </header>

      {notice ? <Notice tone="success">{notice}</Notice> : null}
      {error ? <ErrorNote error={error} onRetry={() => void load()} /> : null}

      {rows === null ? (
        <Loading />
      ) : rows.length === 0 ? (
        <p className="empty-title">{t('inspection.empty')}</p>
      ) : (
        <div className="row-list">
          {rows.map((row) => (
            <div className="row-link" key={row.id}>
              <span className="row-main">
                <span className="row-title mono">{row.certificateNumber}</span>
                <span className="row-sub">
                  {row.inspectorName} · {formatDate(row.inspectedAtUtc, lang)}
                  {row.notes ? ` · ${row.notes.slice(0, 70)}` : ''}
                </span>
              </span>
              <span className="row-side">
                <span className={`pill ${row.passed ? 'pill-ok' : 'pill-danger'}`}>
                  {row.passed ? t('inspection.passed') : t('inspection.failed')}
                </span>
                <span className="row-days">{row.validityDays} {t('inspection.days')}</span>
                <button
                  type="button"
                  className="btn btn-ghost btn-sm"
                  onClick={async () => {
                    const blob = await api.getCertificatePdf(row.id);
                    downloadBlob(blob, `${row.certificateNumber}.pdf`);
                  }}
                >
                  {t('inspection.download')}
                </button>
              </span>
            </div>
          ))}
        </div>
      )}

      <Modal open={open} title={t('inspection.record')} onClose={() => setOpen(false)}>
        <form onSubmit={submit} className="form-stack">
          {formError ? <ErrorNote error={formError} /> : null}

          <Field label={t('inspection.result')}>
            <div className="seg">
              <button
                type="button"
                className={`seg-btn ${passed ? 'is-active' : ''}`}
                onClick={() => setPassed(true)}
              >
                {t('inspection.passed')}
              </button>
              <button
                type="button"
                className={`seg-btn ${!passed ? 'is-active' : ''}`}
                onClick={() => setPassed(false)}
              >
                {t('inspection.failed')}
              </button>
            </div>
          </Field>

          <Field label={t('inspection.date')}>
            <input
              className="input"
              type="date"
              value={inspectedAt}
              max={new Date().toISOString().slice(0, 10)}
              onChange={(event) => setInspectedAt(event.target.value)}
            />
          </Field>

          <Field label={t('inspection.validity')}>
            <input
              className="input"
              type="number"
              min={1}
              max={3650}
              dir="ltr"
              value={validityDays}
              onChange={(event) => setValidityDays(Number(event.target.value))}
            />
          </Field>

          <Field label={t('inspection.notes')}>
            <textarea
              className="input"
              rows={3}
              maxLength={2000}
              value={notes}
              onChange={(event) => setNotes(event.target.value)}
            />
          </Field>

          <div className="form-actions">
            <button type="button" className="btn btn-ghost" onClick={() => setOpen(false)}>
              {t('action.cancel')}
            </button>
            <button type="submit" className="btn btn-primary" disabled={busy}>
              {busy ? t('common.loading') : t('action.save')}
            </button>
          </div>
        </form>
      </Modal>
    </section>
  );
}
