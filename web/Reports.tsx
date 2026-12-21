import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api, type ReportPayload } from './client';
import { useLanguage } from './i18n';
import { downloadBlob } from './format';
import { Card, EmptyState, ErrorNote, Loading, PageHeader } from './ui';

/**
 * The year report, and the paper.
 *
 * The overview answers "how is the lab today". This answers "how did the year go", which is what
 * an auditor asks, and it hands out the sheets the lab signs: the equipment register (ن/202/52),
 * the annual plan (ن/200/52), and the plan for the chosen year. One screen for the numbers and
 * the paper, because that is one errand for the person using it.
 *
 * Every number here comes from the server, computed with the overview's own rules, so the two
 * screens cannot disagree. Where a figure is a judgement, the rule is printed under it.
 */
export default function Reports() {
  const { t, pick, lang } = useLanguage();
  const [year, setYear] = useState<number>(new Date().getFullYear());
  const [data, setData] = useState<ReportPayload | null>(null);
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState<string | null>(null);

  const load = useCallback(async () => {
    setError(null);
    try {
      setData(await api.getReport(year));
    } catch (caught) {
      setError(caught);
    }
  }, [year]);

  useEffect(() => {
    void load();
  }, [load]);

  const download = async (key: string, file: Promise<Blob>, name: string) => {
    setBusy(key);
    try {
      downloadBlob(await file, name);
    } finally {
      setBusy(null);
    }
  };

  const thisYear = new Date().getFullYear();
  const years = [thisYear, thisYear - 1, thisYear - 2];

  return (
    <div className="page page-reports">
      <PageHeader
        title={t('reports.title')}
        lead={t('reports.lead')}
        actions={
          <div className="year-switch" role="group" aria-label={t('reports.year')}>
            {years.map((y) => (
              <button
                key={y}
                type="button"
                className={`year-btn ${y === year ? 'is-active' : ''}`}
                onClick={() => setYear(y)}
              >
                {y}
              </button>
            ))}
          </div>
        }
      />

      <Card title={t('reports.paper')}>
        <p className="card-lead">{t('reports.paperLead')}</p>
        <div className="paper-row">
          <button
            type="button"
            className="paper-btn"
            disabled={busy !== null}
            onClick={() => void download('register', api.printRegister(), `miyar-register-${year}.pdf`)}
          >
            <span className="paper-title">{t('reports.formRegister')}</span>
            <span className="paper-sub">{t('reports.formRegisterSub')}</span>
          </button>
          <button
            type="button"
            className="paper-btn"
            disabled={busy !== null}
            onClick={() => void download('plan', api.printAnnualPlan(year), `miyar-plan-${year}.pdf`)}
          >
            <span className="paper-title">{t('reports.formPlan')}</span>
            <span className="paper-sub">{t('reports.formPlanSub')}</span>
          </button>
        </div>
      </Card>

      {error ? <ErrorNote error={error} onRetry={() => void load()} /> : null}
      {!data && !error ? <Loading label={t('common.loading')} /> : null}

      {data ? (
        <>
          <div className="report-kpis">
            <div className="report-kpi">
              <span className="report-kpi-value mono">{data.issuedThisYear}</span>
              <span className="report-kpi-label">{t('reports.issued')}</span>
              <span className="report-kpi-note">
                {t('reports.vsLastYear', { n: data.issuedLastYear })}
              </span>
            </div>
            <div className="report-kpi">
              <span className="report-kpi-value mono">{data.issuedThisYear === 0 ? '—' : `${data.passRate}%`}</span>
              <span className="report-kpi-label">{t('reports.passRate')}</span>
              <span className="report-kpi-note">
                {t('reports.passedFailed', { p: data.passedThisYear, f: data.failedThisYear })}
              </span>
            </div>
            <div className="report-kpi">
              <span className="report-kpi-value mono">{data.devicesCalibratedThisYear}</span>
              <span className="report-kpi-label">{t('reports.calibratedDevices')}</span>
              <span className="report-kpi-note">{t('reports.ofDevices', { n: data.devices })}</span>
            </div>
            <div className="report-kpi">
              <span className="report-kpi-value mono">{data.complianceRate}%</span>
              <span className="report-kpi-label">{t('reports.compliance')}</span>
              <span className="report-kpi-note">
                {t('reports.complianceNote', { o: data.overdueNow, s: data.outOfServiceNow })}
              </span>
            </div>
          </div>

          <Card title={t('reports.byMonth')}>
            {/* Two forms, one truth. Twelve columns are legible on a desk and illegible on a
                phone, and a squeezed chart is a chart that lies about which bar is over which
                month. The desk keeps the twelve columns; the phone lists the months that have
                work, in the same order, with the same numbers. */}
            <div className="trend trend-tall chart-wide">
              {data.months.map((month) => {
                const max = Math.max(1, ...data.months.map((m) => m.issued));
                return (
                  <div className={`trend-col ${month.issued === 0 ? 'is-empty' : ''}`} key={month.month}>
                    {month.issued === 0 ? (
                      <div className="trend-empty" title={t('reports.noWork')}>
                        <span aria-hidden="true">—</span>
                      </div>
                    ) : (
                      <div className="trend-bars" title={`${month.issued}`}>
                        {/* A month with no failure draws no failure segment at all. The bar has a
                            2 px minimum height so a zero-height segment would still paint a red
                            line, and a red line on a month with no failures is a lie about the
                            one thing this chart exists to show. */}
                        {month.failed > 0 ? (
                          <span className="trend-bar fail" style={{ height: `${(month.failed / max) * 100}%` }} />
                        ) : null}
                        {month.passed > 0 ? (
                          <span className="trend-bar pass" style={{ height: `${(month.passed / max) * 100}%` }} />
                        ) : null}
                      </div>
                    )}
                    <span className="trend-label">{pick(month.monthAr, month.monthEn)}</span>
                  </div>
                );
              })}
            </div>

            <div className="chart-phone">
              {data.issuedThisYear === 0 ? (
                <EmptyState title={t('reports.noWork')} />
              ) : (
                data.months
                  .filter((month) => month.issued > 0)
                  .map((month) => {
                    const max = Math.max(1, ...data.months.map((m) => m.issued));
                    return (
                      <div className="month-row" key={month.month}>
                        <span className="month-name">{pick(month.monthAr, month.monthEn)}</span>
                        <span className="month-bar">
                          <span className="month-fill" style={{ width: `${(month.issued / max) * 100}%` }}>
                            <span className="month-fill-pass" style={{ width: `${(month.passed / month.issued) * 100}%` }} />
                          </span>
                        </span>
                        <span className="month-value mono">{month.issued}</span>
                      </div>
                    );
                  })
              )}
              <p className="card-foot">
                {t('reports.phoneChartNote', {
                  n: data.months.filter((month) => month.issued === 0).length
                })}
              </p>
            </div>

            <div className="trend-legend">
              <span><i style={{ background: 'var(--accent)' }} />{t('inspection.passed')}</span>
              <span><i style={{ background: '#d96a5f' }} />{t('inspection.failed')}</span>
            </div>
            <p className="card-foot">{t('reports.monthNote')}</p>
          </Card>

          <Card title={t('reports.byDepartment')}>
            <div className="report-table">
              <div className="report-row report-head">
                <span>{t('reports.department')}</span>
                <span>{t('reports.devicesShort')}</span>
                <span>{t('reports.issuedShort')}</span>
                <span>{t('reports.failedShort')}</span>
                <span>{t('reports.complianceShort')}</span>
              </div>
              {data.departments.map((row) => (
                <div className="report-row" key={row.departmentId}>
                  <span className="report-dept">
                    <span className="report-dept-name">{pick(row.nameAr, row.nameEn)}</span>
                    <span className="report-dept-code mono">{row.code}</span>
                  </span>
                  <span data-label={t('reports.devicesShort')}>{row.devices}</span>
                  <span data-label={t('reports.issuedShort')}>{row.issuedThisYear}</span>
                  <span data-label={t('reports.failedShort')} className={row.failedThisYear > 0 ? 'is-bad' : ''}>
                    {row.failedThisYear}
                  </span>
                  <span data-label={t('reports.complianceShort')} className="report-bar-cell">
                    <span className="report-bar">
                      <span style={{ width: `${row.complianceRate}%` }} />
                    </span>
                    <span className="mono">{row.complianceRate}%</span>
                  </span>
                </div>
              ))}
              {data.departments.length === 0 ? <EmptyState title={t('reports.emptyDepartments')} /> : null}
            </div>
          </Card>

          <Card title={t('reports.failing')}>
            {data.failingDevices.length === 0 ? (
              <EmptyState title={t('reports.failingEmpty')} hint={t('reports.failingEmptyHint')} />
            ) : (
              <div className="row-list">
                {data.failingDevices.map((device) => (
                  <Link className="row-link" key={device.equipmentId} to={`/equipment/${device.equipmentId}`}>
                    <span className="row-main">
                      <span className="row-title mono">{device.label}</span>
                      <span className="row-sub">{pick(device.departmentNameAr, device.departmentNameEn)}</span>
                    </span>
                    <span className="row-side">
                      <span className="pill pill-danger">{t('reports.failures', { n: device.failures })}</span>
                      <span className="row-days">{device.serialNumber}</span>
                    </span>
                  </Link>
                ))}
              </div>
            )}
            <p className="card-foot">{t('reports.failingRule')}</p>
          </Card>

          <p className="report-stamp">{t('reports.generated')}</p>
        </>
      ) : null}
    </div>
  );
}
