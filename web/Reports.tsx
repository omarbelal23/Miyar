import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api, type PeriodPayload, type ReportPayload } from './client';
import { useLanguage } from './i18n';
import { downloadBlob, formatDate } from './format';
import { Card, EmptyState, ErrorNote, Loading, PageHeader } from './ui';
import DateField from './DateField';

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
  const [year, setYear] = useState<number>(new Date().getFullYear());
  // The period the two forms are printed for. Empty month means the whole year; empty year means
  // the whole register, which is what the form was always printed for.
  const [paperMonth, setPaperMonth] = useState<number | null>(null);
  // The two forms print for any year, not only the years the register already holds: the lab
  // plans ahead, and a year with no devices is a year the screen should name, not hide.
  const [paperYear, setPaperYear] = useState<number | null>(null);
  const [paperCount, setPaperCount] = useState<number | null>(null);
  const [paperYears, setPaperYears] = useState<number[]>([]);

  useEffect(() => {
    let live = true;
    api
      .getPaperYears()
      .then((payload) => {
        if (!live) return;
        setPaperYears(payload.years);
        // Open on the year the register is actually due in, so the first sheet printed is not a
        // blank one.
        if (payload.defaultYear) {
          setYear(payload.defaultYear);
          setPaperYear((current) => current ?? payload.defaultYear);
        }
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
  const [from, setFrom] = useState(() => isoOf(startOfMonth(new Date(), 0)));
  const [to, setTo] = useState(() => isoOf(endOfMonth(new Date(), 0)));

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
      setPeriod(await api.getPeriod(from, to));
    } catch (caught) {
      setPeriodError(caught);
    }
  }, [from, to]);

  useEffect(() => {
    void loadPeriod();
  }, [loadPeriod]);

  const pickMonth = (offset: number, span = 1) => {
    const base = new Date();
    setFrom(isoOf(startOfMonth(base, offset)));
    setTo(isoOf(endOfMonth(base, offset + span - 1)));
  };

  const effectivePaperYear = paperYear ?? year;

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

  // The years the paper can be printed for come from the register itself, not from the clock: every
  // device in this register is due in 2027, and a list of "now and the two before it" offered three
  // years that hold nothing, which is why the sheet came out blank for a month that has devices.
  const years = paperYears.length > 0 ? paperYears : [year];

  return (
    <div className="page page-reports">
      <PageHeader
        title={t('reports.title')}
        lead={t('reports.lead')}
        actions={
          <div className="year-pick">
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
            <label className="year-type">
              <span className="field-label">{t('reports.anyYear')}</span>
              <input
                className="input mono"
                type="number"
                min={2000}
                max={2100}
                value={year}
                onChange={(event) => {
                  const next = Number(event.target.value);
                  if (Number.isFinite(next) && next >= 2000 && next <= 2100) setYear(next);
                }}
              />
            </label>
          </div>
        }
      />

      <Card title={t('period.title')}>
        <p className="card-lead">{t('period.lead')}</p>

        <div className="period-chips">
          <button type="button" className="chip" onClick={() => pickMonth(0)}>{t('period.thisMonth')}</button>
          <button type="button" className="chip" onClick={() => pickMonth(-1)}>{t('period.lastMonth')}</button>
          <button type="button" className="chip" onClick={() => pickMonth(1)}>{t('period.nextMonth')}</button>
          <button type="button" className="chip" onClick={() => pickMonth(1, 2)}>{t('period.nextTwo')}</button>
        </div>

        <div className="period-range">
          <div className="period-field">
            <DateField label={t('period.from')} value={from} onChange={setFrom} />
          </div>
          <div className="period-field">
            <DateField label={t('period.to')} value={to} onChange={setTo} />
          </div>
        </div>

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
            onClick={() => void download('pdf', api.exportPeriod(from, to, 'pdf'), `miyar-period-${from}-${to}.pdf`)}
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
            onClick={() => void download('xlsx', api.exportPeriod(from, to, 'xlsx'), `miyar-period-${from}-${to}.xlsx`)}
          >
            <span className="paper-title">{t('period.exportExcel')}</span>
            <span className="paper-sub">{t('period.exportExcelSub')}</span>
          </button>
        </div>

        <p className="card-foot">{t('period.rule')}</p>
        <p className="card-foot">{t('period.missedRule')}</p>
        <p className="card-foot">{t('period.reconcile')}</p>
      </Card>

      <Card title={t('reports.paper')}>
        <p className="card-lead">{t('reports.paperLead')}</p>
        <div className="paper-period">
          <label className="field">
            <span className="field-label">{t('reports.paperYear')}</span>
            <input
              className="input mono"
              type="number"
              min={2000}
              max={2100}
              value={effectivePaperYear}
              onChange={(event) => {
                const next = Number(event.target.value);
                if (Number.isFinite(next) && next >= 2000 && next <= 2100) setPaperYear(next);
              }}
            />
          </label>
          <label className="field">
            <span className="field-label">{t('reports.paperMonth')}</span>
            <input
              className="input mono"
              type="number"
              min={1}
              max={12}
              value={paperMonth ?? ''}
              placeholder={t('reports.paperWholeYearShort')}
              onChange={(event) => {
                const raw = event.target.value;
                if (raw === '') {
                  setPaperMonth(null);
                  return;
                }
                const next = Number(raw);
                if (Number.isFinite(next) && next >= 1 && next <= 12) setPaperMonth(next);
              }}
            />
            <span className="field-hint">{t('reports.paperMonthHint')}</span>
          </label>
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
