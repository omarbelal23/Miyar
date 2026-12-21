import React, { useCallback, useEffect, useState } from 'react';
import { api } from './client';
import type { Inspection } from './types';
import { useLanguage } from './i18n';
import { downloadBlob, formatDate } from './format';
import { ErrorNote, Loading, Notice } from './ui';

/**
 * The calibrations recorded on one device, newest first, with the one button that records the
 * next one. The form itself lives in the guided flow so there is a single way to record a
 * calibration in Miyar, whether it is started from the overview, the list or this page.
 */
export default function InspectionPanel({
  equipmentId,
  onRecord,
  notice
}: {
  equipmentId: number;
  onRecord: () => void;
  notice?: string | null;
}) {
  const { t, lang } = useLanguage();
  const [rows, setRows] = useState<Inspection[] | null>(null);
  const [error, setError] = useState<unknown>(null);

  const load = useCallback(async () => {
    try {
      const page = await api.listInspections({ equipmentId, page: 1, pageSize: 50 });
      setRows(page.items);
      setError(null);
    } catch (caught) {
      setError(caught);
    }
  }, [equipmentId]);

  useEffect(() => {
    void load();
  }, [load]);

  return (
    <section className="card">
      <header className="card-head">
        <h2>{t('inspection.history')}</h2>
        <div className="card-actions">
          <button type="button" className="btn btn-primary btn-sm" onClick={onRecord}>
            {t('inspection.record')}
          </button>
        </div>
      </header>

      {notice ? <Notice tone="success">{notice}</Notice> : null}
      {error ? <ErrorNote error={error} onRetry={() => void load()} /> : null}

      {rows === null ? (
        <Loading />
      ) : rows.length === 0 ? (
        <>
          <p className="empty-title">{t('inspection.empty')}</p>
          <p className="muted small">{t('inspection.emptyHint')}</p>
        </>
      ) : (
        <div className="row-list">
          {rows.map((row) => (
            <div className="row-link" key={row.id}>
              <span className="row-main">
                <span className="row-title mono">{row.certificateNumber}</span>
                <span className="row-sub">
                  {row.inspectorName} · {formatDate(row.inspectedAtUtc, lang)}
                </span>
              </span>
              <span className="row-side">
                <span className={`pill ${row.passed ? 'pill-ok' : 'pill-danger'}`}>
                  {row.passed ? t('inspection.passed') : t('inspection.failed')}
                </span>
                <span className="row-days">
                  {row.validityDays} {t('inspection.days')}
                </span>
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
    </section>
  );
}
