import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api, type PeriodPayload, type ReportPayload } from './client';
import { useLanguage } from './i18n';
import { downloadBlob, formatDate } from './format';
import { Card, EmptyState, ErrorNote, Loading, PageHeader } from './ui';
import PeriodPicker, { periodFor, type Period } from './PeriodPicker';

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
// The phone shows the first few devices of each list and says where the rest is; the workbook
// carries every row. A sideways-scrolling table on a phone is not a list he can read.
const screenRows = 8;

export default function Reports() {
  const { t, pick, lang } = useLanguage();
  // One control, one period: the year report reads the year it sits in, the period report reads
  // the range itself, so the two cards on this page can never be talking about different periods.
  const [pagePeriod, setPagePeriod] = useState<Period>(() =>
    periodFor(new Date().getFullYear(), new Date().getMonth() + 1)
  );
  const year = pagePeriod.year;
  // The period the two forms are printed for. Empty month means the whole year; empty year means
  // the whole register, which is what the form was always printed for.
  // The two forms print for any month or year, chosen with the same control as the page period.
  const [paperPeriod, setPaperPeriod] = useState<Period>(() => periodFor(new Date().getFullYear(), null));
  const [paperCount, setPaperCount] = useState<number | null>(null);
  const paperYear = paperPeriod.year;
  const paperMonth = paperPeriod.mode === 'month' ? paperPeriod.month : null;
  const [paperYears, setPaperYears] = useState<number[]>([]);
  // The year the register's due dates point at, as the API works it out: the plan year, which is
  // the sheet the client signs. Not guessed from the list of years here.
  const [planYear, setPlanYear] = useState(0);

  useEffect(() => {
    let live = true;
    api
      .getPaperYears()
      .then((payload) => {
        if (!live) return;
        setPaperYears(payload.years);
        setPlanYear(payload.defaultYear ?? 0);
        // The forms open on the same year the page above is on. Opening them on the register's due
        // year put the panel on 2027 while the page said 2026, and the two blocks then told two
        // different stories about the same year.
        setPaperPeriod((current) => current);
      })
      .catch(() => setPaperYears([]));
    return () => {
      live = false;
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const MONTH_KEYS = [
    'month.1', 'month.2', 'month.3', 'month.4', 'month.5', 'month.6',
    'month.7', 'month.8', 'month.9', 'month.10', 'month.11', 'month.12'
  ] as const;
  const [data, setData] = useState<ReportPayload | null>(null);
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const [period, setPeriod] = useState<PeriodPayload | null>(null);
  const [periodError, setPeriodError] = useState<unknown>(null);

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

  const loadPeriod = useCallback(async () => {
    setPeriodError(null);
    try {
      setPeriod(await api.getPeriod(pagePeriod.from, pagePeriod.to));
    } catch (caught) {
      setPeriodError(caught);
    }
  }, [pagePeriod.from, pagePeriod.to]);

  useEffect(() => {
    void loadPeriod();
  }, [loadPeriod]);

  const effectivePaperYear = paperYear;

  useEffect(() => {
    let live = true;
    setPaperCount(null);
    api
      .printCount(effectivePaperYear, paperMonth)
      .then((payload) => live && setPaperCount(payload.count))
      .catch(() => live && setPaperCount(null));
    return () => {
      live = false;
    };
  }, [effectivePaperYear, paperMonth]);

  const download = async (key: string, file: Promise<Blob>, name: string) => {
    setBusy(key);
    try {
      downloadBlob(await file, name);
    } finally {
      setBusy(null);
    }
  };

  return (
    <div className="page page-reports">
      <PageHeader
        title={t('reports.title')}
        lead={t('reports.lead')}

      />

      <Card title={t('period.title')} actions={<PeriodPicker value={pagePeriod} onChange={setPagePeriod} />}>
        <p className="card-lead">{t('period.lead')}</p>

        {periodError ? <ErrorNote error={periodError} onRetry={() => void loadPeriod()} /> : null}

        {period ? (
          <div className="period-split">
            <div className="period-half">
              <h3 className="period-half-title">{t('period.done')}</h3>
              <div className="period-figure">
                <span className="period-number mono">{period.done}</span>
                <span className="period-caption">{t('period.doneCount')}</span>
              </div>
              <p className="period-line">{t('period.passedFailed', { p: period.passed, f: period.failed })}</p>
              <p className="period-line">{t('period.devices')}: <b className="mono">{period.devicesCalibrated}</b></p>

              <h4 className="period-sub">{t('period.who')}</h4>
              {period.inspectors.length === 0 ? (
                <p className="period-line muted">{t('period.nobody')}</p>
              ) : (
                <div className="period-people">
                  {period.inspectors.map((person) => (
                    <div className="period-person" key={person.name}>
                      <span>{person.name}</span>
                      <span className="mono">{person.done}</span>
                    </div>
                  ))}
                </div>
              )}

              <h4 className="period-sub">{t('period.doneList')}</h4>
              {period.rows.length === 0 ? (
                <p className="period-line muted">{t('period.noDone')}</p>
              ) : (
                <div className="period-people">
                  {period.rows.slice(0, screenRows).map((row) => (
                    <Link className="period-person is-link" key={row.certificateNumber} to={`/equipment/${row.equipmentId}`}>
                      <span>
                        <span className="mono">{row.label}</span>
                        <span className="period-person-sub">{pick(row.departmentNameAr, row.departmentNameEn)}</span>
                      </span>
                      <span className={row.passed ? 'period-verdict is-ok' : 'period-verdict is-bad'}>
                        {row.passed ? t('period.pass') : t('period.fail')}
                      </span>
                    </Link>
                  ))}
                  {period.rows.length > screenRows ? (
                    <p className="period-line muted">
                      {t('period.moreInWorkbook', { n: period.rows.length - screenRows })}
                    </p>
                  ) : null}
                </div>
              )}
            </div>

            <div className="period-half">
              <h3 className="period-half-title">{t('period.due')}</h3>
              <div className="period-figure">
                <span className="period-number mono">{period.dueInPeriod}</span>
                <span className="period-caption">{t('period.dueCount')}</span>
              </div>
              <p className="period-line">
                {t('period.dueDone')}: <b className="mono">{period.dueDone}</b> · {t('period.dueMissed')}:{' '}
                <b className={`mono ${period.dueMissed > 0 ? 'is-bad' : ''}`}>{period.dueMissed}</b>
              </p>
              {period.carriedOver > 0 ? (
                <>
                  <p className="period-line">
                    {t('period.carried')}: <b className="mono">{period.carriedOver}</b>
                  </p>
                  <div className="period-people">
                    {period.carried.slice(0, screenRows).map((device) => (
                      <Link className="period-person is-link" key={`carried-${device.equipmentId}`} to={`/equipment/${device.equipmentId}`}>
                        <span>
                          <span className="mono">{device.label}</span>
                          <span className="period-person-sub">{pick(device.departmentNameAr, device.departmentNameEn)}</span>
                        </span>
                        <span className="mono">{formatDate(device.dueAtUtc, lang)}</span>
                      </Link>
                    ))}
                    {period.carriedOver > period.carried.length ? (
                      <p className="period-line muted">
                        {t('period.moreInWorkbook', { n: period.carriedOver - period.carried.length })}
                      </p>
                    ) : null}
                  </div>
                </>
              ) : null}

              <h4 className="period-sub">{t('period.missedList')}</h4>
              {period.missed.length === 0 ? (
                <p className="period-line muted">{t('period.noMissed')}</p>
              ) : (
                <div className="period-people">
                  {period.missed.map((device) => (
                    <Link className="period-person is-link" key={device.equipmentId} to={`/equipment/${device.equipmentId}`}>
                      <span>
                        <span className="mono">{device.label}</span>
                        <span className="period-person-sub">
                          {pick(device.departmentNameAr, device.departmentNameEn)}
                        </span>
                      </span>
                      <span className="mono">{formatDate(device.dueAtUtc, lang)}</span>
                    </Link>
                  ))}
                  {period.dueMissed > period.missed.length ? (
                    <p className="period-line muted">
                      {t('period.moreInWorkbook', { n: period.dueMissed - period.missed.length })}
                    </p>
                  ) : null}
                </div>
              )}
            </div>
          </div>
        ) : null}

        <div className="period-export">
          <button
            type="button"
            className="paper-btn"
            disabled={busy !== null}
            onClick={() => void download('pdf', api.exportPeriod(pagePeriod.from, pagePeriod.to, 'pdf'), `miyar-period-${pagePeriod.from}-${pagePeriod.to}.pdf`)}
          >
            <span className="paper-title">{t('period.exportPdf')}</span>
            <span className="paper-sub">
              {period ? t('period.pdfPages', { n: period.pdfPages }) : t('period.exportPdfSub')}
            </span>
          </button>
          <button
            type="button"
            className="paper-btn"
            disabled={busy !== null}
            onClick={() => void download('xlsx', api.exportPeriod(pagePeriod.from, pagePeriod.to, 'xlsx'), `miyar-period-${pagePeriod.from}-${pagePeriod.to}.xlsx`)}
          >
            <span className="paper-title">{t('period.exportExcel')}</span>
            <span className="paper-sub">{t('period.exportExcelSub')}</span>
          </button>
        </div>

        <p className="card-foot">{t('period.rule')}</p>
        <p className="card-foot">{t('period.missedRule')}</p>
        <p className="card-foot">{t('period.reconcile')}</p>
      </Card>

      <Card
        title={t('reports.paper')}
        actions={<PeriodPicker value={paperPeriod} onChange={setPaperPeriod} allowDays={false} />}
      >
        <p className="card-lead">{t('reports.paperLead')}</p>
        <div className="paper-period">
          <p className="tiny muted">{t('reports.paperPeriodHint')}</p>
        </div>

        {paperCount === 0 ? (
          <p className="paper-empty">
            {paperMonth === null
              ? t('reports.paperEmptyYear', { year: effectivePaperYear })
              : t('reports.paperEmptyMonth', {
                  month: MONTH_KEYS[paperMonth - 1] ? t(MONTH_KEYS[paperMonth - 1]) : String(paperMonth),
                  year: effectivePaperYear
                })}
            {/* The register's own plan year, one press away. A year with nothing in it is not a
                dead end: the lab's plan is for a different year, and the sheet it signs is that
                one. Naming the year here beats making somebody work out which year to pick. */}
            {planYear && planYear !== effectivePaperYear ? (
              <button
                type="button"
                className="btn btn-ghost btn-sm"
                style={{ marginInlineStart: 8 }}
                onClick={() => setPaperPeriod(periodFor(planYear, null))}
              >
                {t('reports.paperUsePlanYear', { year: planYear })}
              </button>
            ) : null}
          </p>
        ) : paperCount !== null ? (
          <p className="tiny muted">{t('reports.paperCount', { n: paperCount })}</p>
        ) : null}
        <div className="paper-row">
          <button
            type="button"
            className="paper-btn"
            disabled={busy !== null || paperCount === 0}
            onClick={() =>
              void download(
                'register',
                api.printRegister(undefined, effectivePaperYear, paperMonth),
                `miyar-register-${paperMonth === null ? effectivePaperYear : `${effectivePaperYear}-${String(paperMonth).padStart(2, '0')}`}.pdf`
              )
            }
          >
            <span className="paper-title">{t('reports.formRegister')}</span>
            <span className="paper-sub">{t('reports.formRegisterSub')}</span>
          </button>
          <button
            type="button"
            className="paper-btn"
            disabled={busy !== null || paperCount === 0}
            onClick={() =>
              void download(
                'plan',
                api.printAnnualPlan(effectivePaperYear, paperMonth),
                `miyar-plan-${paperMonth === null ? effectivePaperYear : `${effectivePaperYear}-${String(paperMonth).padStart(2, '0')}`}.pdf`
              )
            }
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
              {/* A percentage needs something to be a percentage of. With nothing recorded the
                  figure is not 100%, it is a question the register cannot answer yet. */}
              <span className="report-kpi-value mono">
                {data.complianceRate === null || data.complianceRate === undefined
                  ? '—'
                  : `${data.complianceRate}%`}
              </span>
              <span className="report-kpi-label">{t('reports.compliance')}</span>
              <span className="report-kpi-note">
                {data.complianceRate === null || data.complianceRate === undefined
                  ? t('reports.complianceNothing')
                  : t('reports.complianceNote', { o: data.overdueNow, s: data.outOfServiceNow, n: data.recordedDevices ?? 0 })}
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
                    {row.complianceRate === null || row.complianceRate === undefined ? (
                      <span className="tiny muted">{t('reports.complianceNothing')}</span>
                    ) : (
                      <>
                        <span className="report-bar">
                          <span style={{ width: `${row.complianceRate}%` }} />
                        </span>
                        <span className="mono">{row.complianceRate}%</span>
                        <span className="tiny muted">{t('reports.complianceOf', { n: row.recordedDevices ?? 0 })}</span>
                      </>
                    )}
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

function startOfMonth(base: Date, offset: number): Date {
  return new Date(base.getFullYear(), base.getMonth() + offset, 1);
}

function endOfMonth(base: Date, offset: number): Date {
  return new Date(base.getFullYear(), base.getMonth() + offset + 1, 0);
}

function isoOf(date: Date): string {
  const month = `${date.getMonth() + 1}`.padStart(2, '0');
  const day = `${date.getDate()}`.padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}
