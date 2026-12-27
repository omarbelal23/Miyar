import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from './client';
import type { Inspection } from './types';
import { useLanguage } from './i18n';
import { downloadBlob, formatDate, formatTime } from './format';
import { Card, EmptyState, ErrorNote, Loading, Modal, PageHeader, Pager } from './ui';
import { useAuth } from './auth';
import Skeleton from './Skeleton';
import CalibrationWizard from './CalibrationWizard';

const PAGE_SIZE = 20;

/** The form a certificate printed on, named the way the lab names its three sheets. A record that
 *  never recorded a form prints a dash: the default it fell back to is not what it says. */
const FORM_LABEL: Record<string, 'inspection.form.accredited' | 'inspection.form.unaccredited' | 'inspection.form.internal'> = {
  accredited: 'inspection.form.accredited',
  unaccredited: 'inspection.form.unaccredited',
  internal: 'inspection.form.internal'
};

/**
 * Every inspection the caller may see, newest first, with the certificate number as the
 * identifier people actually quote. Filtering is server-side so the totals stay honest.
 */
export default function Inspections() {
  const { t: translate } = useLanguage();
  const { t, lang, pick } = useLanguage();
  const { isAdmin } = useAuth();

  const downloadCertificate = async (row: Inspection) => {
    try {
      const blob = await api.inspectionFormPdf(row.id);
      downloadBlob(blob, `${row.certificateNumber}.pdf`);
    } catch {
      /* the row's own error surface is enough: a failed download leaves the screen as it was */
    }
  };

  // Cancelling a certificate: who asked, why, and whether the request is in flight.
  const [voidTarget, setVoidTarget] = useState<Inspection | null>(null);
  const [voidReason, setVoidReason] = useState('');
  const [voiding, setVoiding] = useState(false);
  const [voidError, setVoidError] = useState<unknown>(null);

  const openVoid = (row: Inspection) => {
    setVoidTarget(row);
    setVoidReason('');
    setVoidError(null);
  };

  const confirmVoid = async () => {
    if (!voidTarget || voidReason.trim().length === 0) return;
    setVoiding(true);
    setVoidError(null);
    try {
      await api.voidInspection(voidTarget.id, voidReason.trim());
      setVoidTarget(null);
      setVoidReason('');
      await load();
    } catch (caught) {
      setVoidError(caught);
    } finally {
      setVoiding(false);
    }
  };

  const [exporting, setExporting] = useState<'xlsx' | 'pdf' | null>(null);
  const [exportNote, setExportNote] = useState<string | null>(null);

  const exportFile = async (format: 'xlsx' | 'pdf') => {
    setExporting(format);
    setExportNote(null);
    try {
      const blob = await api.exportInspections({
        search: search.trim() || undefined,
        result: result || undefined,
        format
      });
      const stamp = new Date().toISOString().slice(0, 10);
      downloadBlob(blob, `miyar-inspections-${stamp}.${format}`);
      setExportNote(t('inspection.exported'));
    } catch (caught) {
      setError(caught);
    } finally {
      setExporting(null);
    }
  };

  const [savingForm, setSavingForm] = useState<number | null>(null);

  // One press records the form an already-issued certificate printed on. The server stores the
  // template, and the list reloads from the record itself rather than trusting the screen.
  const recordForm = async (row: Inspection, form: string) => {
    if (!form) return;
    setSavingForm(row.id);
    setError(null);
    try {
      await api.setInspectionForm(row.id, form);
      await load();
    } catch (caught) {
      setError(caught);
    } finally {
      setSavingForm(null);
    }
  };

  const [wizardOpen, setWizardOpen] = useState(false);
  const [rows, setRows] = useState<Inspection[] | null>(null);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [result, setResult] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await api.listInspections({
        search: search.trim() || undefined,
        result: result || undefined,
        page,
        pageSize: PAGE_SIZE
      });
      setRows(data.items);
      setTotal(data.totalCount);
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, [search, result, page]);

  useEffect(() => {
    void load();
  }, [load]);

  return (
    <>
      <PageHeader
        title={t('inspection.title')}
        lead={rows === null ? undefined : t('inspection.lead', { n: total })}
        actions={
          <button type="button" className="btn btn-primary btn-lg" onClick={() => setWizardOpen(true)}>
            <span className="btn-plus">+</span>
            {t('wiz.open')}
          </button>
        }
      />

      <Card>
        <div className="toolbar">
          <input
            className="input"
            type="search"
            placeholder={t('inspection.searchPlaceholder')}
            value={search}
            onChange={(event) => {
              setPage(1);
              setSearch(event.target.value);
            }}
          />
          <select
            className="input"
            value={result}
            onChange={(event) => {
              setPage(1);
              setResult(event.target.value);
            }}
          >
            <option value="">{t('inspection.allResults')}</option>
            <option value="pass">{t('inspection.passed')}</option>
            <option value="fail">{t('inspection.failed')}</option>
          </select>

          <span className="toolbar-gap" />

          <button
            type="button"
            className="btn btn-ghost"
            onClick={() => void exportFile('xlsx')}
            disabled={exporting !== null}
          >
            {exporting === 'xlsx' ? t('inspection.exporting') : t('inspection.exportExcel')}
          </button>
          <button
            type="button"
            className="btn btn-ghost"
            onClick={() => void exportFile('pdf')}
            disabled={exporting !== null}
          >
            {exporting === 'pdf' ? t('inspection.exporting') : t('inspection.exportPdf')}
          </button>
        </div>

        {exportNote ? <p className="muted small" dir="auto">{exportNote}</p> : null}

        {error ? <ErrorNote error={error} onRetry={() => void load()} /> : null}
        {loading && rows === null ? <Skeleton kind="list" rows={6} /> : null}

        {rows && rows.length === 0 ? (
          <EmptyState
            title={t('inspection.empty')}
            hint={t('inspection.emptyHint')}
            action={
              <button type="button" className="btn btn-primary" onClick={() => setWizardOpen(true)}>
                {t('inspection.emptyAction')}
              </button>
            }
          />
        ) : null}

        {rows && rows.length > 0 ? (
          <>
            <div className="table-wrap">
              <table className="table">
                <thead>
                  <tr>
                    <th>{t('inspection.certificate')}</th>
                    <th>{t('inspection.form')}</th>
                    <th>{t('inspection.device')}</th>
                    <th>{t('inspection.inspector')}</th>
                    <th>{t('inspection.date')}</th>
                    <th>{t('inspection.time')}</th>
                    <th>{t('inspection.result')}</th>
                    <th>{t('inspection.nextDue')}</th>
                    <th aria-label={t('inspection.download')} />
                  </tr>
                </thead>
                <tbody>
                  {rows.map((row) => (
                    <tr key={row.id}>
                      <td className="mono" data-label={t('inspection.certificate')}>
                        <span className="cert-cell">
                          <span className="cert-line">
                            <span className={row.isVoided ? 'cert-voided' : undefined}>{row.certificateNumber}</span>
                            {row.isVoided ? (
                              <span className="pill pill-danger">{t('inspection.voided')}</span>
                            ) : null}
                          </span>
                          {row.isVoided ? (
                            <span className="table-sub void-reason">
                              {t('inspection.voidedLine', {
                                by: row.voidedByName ?? '',
                                date: row.voidedAtUtc ? formatDate(row.voidedAtUtc, lang) : '',
                                reason: row.voidReason ?? ''
                              })}
                            </span>
                          ) : null}
                        </span>
                      </td>
                      <td data-label={t('inspection.form')}>
                        {row.isVoided ? (
                          <span className="muted">—</span>
                        ) : row.certificateForm ? (
                          t(FORM_LABEL[row.certificateForm])
                        ) : (
                          /* A record issued before the form was required says so here rather than
                             printing a dash: a dash reads as "not applicable", and this is a form
                             nobody chose. One press records it, and the record stops being ambiguous. */
                          <span className="form-missing">
                            <span className="pill pill-warn">{t('inspection.formMissing')}</span>
                            <select
                              className="input form-missing-select"
                              value=""
                              disabled={savingForm === row.id}
                              title={t('inspection.formMissingHint')}
                              onChange={(event) => void recordForm(row, event.target.value)}
                            >
                              <option value="" disabled>
                                {t('inspection.formChoose')}
                              </option>
                              {Object.entries(FORM_LABEL).map(([key, label]) => (
                                <option key={key} value={key}>
                                  {t(label)}
                                </option>
                              ))}
                            </select>
                          </span>
                        )}
                      </td>
                      <td data-label={t('inspection.device')}>
                        <Link to={`/equipment/${row.equipmentId}`} className="table-link">
                          <span className="mono">{row.equipmentLabel}</span>
                          <span className="table-sub">{pick(row.departmentNameAr, row.departmentNameEn)}</span>
                        </Link>
                      </td>
                      <td data-label={t('inspection.inspector')}>{row.inspectorName}</td>
                      <td data-label={t('inspection.date')}>{formatDate(row.inspectedAtUtc, lang)}</td>
                      <td data-label={t('inspection.time')}>{formatTime(row.inspectedAtUtc, lang)}</td>
                      <td data-label={t('inspection.result')}>
                        <span className={`pill ${row.passed ? 'pill-ok' : 'pill-danger'}`}>
                          {row.passed ? t('inspection.passed') : t('inspection.failed')}
                        </span>
                      </td>
                      <td data-label={t('inspection.nextDue')}>{formatDate(row.nextDueAtUtc, lang)}</td>
                      <td className="cell-actions">
                        <button
                          type="button"
                          className="btn btn-ghost btn-sm"
                          onClick={() => void downloadCertificate(row)}
                        >
                          {t('inspection.download')}
                        </button>
                        {isAdmin && !row.isVoided ? (
                          <button
                            type="button"
                            className="btn btn-ghost btn-sm btn-void"
                            onClick={() => openVoid(row)}
                          >
                            {t('inspection.void')}
                          </button>
                        ) : null}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>

            <Pager
              page={page}
              pageSize={PAGE_SIZE}
              totalCount={total}
              onPage={(next) => setPage(next)}
            />
          </>
        ) : null}
      </Card>

      {/* Cancelling a numbered certificate. The dialog says the number out loud, says what
          cancelling costs (the number is never reused, the sheet stops verifying), and the button
          that does it is named for the act rather than "OK", so it cannot be clicked through by
          someone expecting a confirmation box. */}
      <Modal
        open={voidTarget !== null}
        title={t('inspection.voidTitle')}
        onClose={() => (voiding ? undefined : setVoidTarget(null))}
        footer={
          <>
            <button type="button" className="btn btn-ghost" onClick={() => setVoidTarget(null)} disabled={voiding}>
              {t('action.cancel')}
            </button>
            <button
              type="button"
              className="btn btn-danger"
              onClick={() => void confirmVoid()}
              disabled={voiding || voidReason.trim().length === 0}
            >
              {voiding ? t('common.saving') : t('inspection.voidConfirm')}
            </button>
          </>
        }
      >
        {voidTarget ? (
          <div className="void-dialog">
            <p className="void-lead">{t('inspection.voidLead', { n: voidTarget.certificateNumber })}</p>
            <ul className="void-points">
              <li>{t('inspection.voidPoint1')}</li>
              <li>{t('inspection.voidPoint2')}</li>
              <li>{t('inspection.voidPoint3')}</li>
            </ul>
            <label className="void-label" htmlFor="void-reason">
              {t('inspection.voidReasonLabel')}
            </label>
            <textarea
              id="void-reason"
              className="input void-textarea"
              rows={3}
              value={voidReason}
              placeholder={t('inspection.voidReasonPlaceholder')}
              onChange={(event) => setVoidReason(event.target.value)}
              dir="auto"
            />
            {voidError ? <ErrorNote error={voidError} /> : null}
          </div>
        ) : null}
      </Modal>

      <CalibrationWizard
        open={wizardOpen}
        onClose={() => setWizardOpen(false)}
        onRecorded={() => void load()}
      />
    </>
  );
}
