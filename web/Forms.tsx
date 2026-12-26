import React, { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from './client';
import { useLanguage } from './i18n';
import { downloadBlob } from './format';
import { Card, PageHeader } from './ui';
import PeriodPicker, { periodFor, type Period } from './PeriodPicker';

/**
 * The paper.
 *
 * The lab signs three things: the equipment register (ن/202/52), the annual plan (ن/200/52), and
 * the three calibration certificates. The register and the plan are printed here, for any month or
 * year, straight from the register itself. A certificate is not a blank form: its numbers are one
 * device's readings on one day, so it prints from that device's page and this page says so instead
 * of pretending to print it.
 *
 * This page used to be the bottom half of التقارير, under the year's numbers. Printing and reading
 * are two errands, and the person carrying the second one should not have to scroll past the first.
 */

// A phone shows the count; the sheet carries every row. Twelve columns of a plan on a phone is
// not a sheet anybody can read.
export default function Forms() {
  const { t } = useLanguage();
  const MONTH_KEYS = [
    'month.1', 'month.2', 'month.3', 'month.4', 'month.5', 'month.6',
    'month.7', 'month.8', 'month.9', 'month.10', 'month.11', 'month.12'
  ] as const;

  // The period the two forms are printed for. Empty month means the whole year.
  const [paperPeriod, setPaperPeriod] = useState<Period>(() => periodFor(new Date().getFullYear(), null));
  const [paperCount, setPaperCount] = useState<number | null>(null);
  const paperYear = paperPeriod.year;
  const paperMonth = paperPeriod.mode === 'month' ? paperPeriod.month : null;
  // The year the register's due dates point at, as the API works it out: the plan year, which is
  // the sheet the client signs. Not guessed here.
  const [planYear, setPlanYear] = useState(0);
  const [busy, setBusy] = useState<string | null>(null);

  useEffect(() => {
    let live = true;
    api
      .getPaperYears()
      .then((payload) => {
        if (!live) return;
        setPlanYear(payload.defaultYear ?? 0);
        // The page opens on the year the register's due dates point at, which is the year the lab
        // signs a plan for. Opening on the calendar year showed an empty sheet with two dead
        // buttons and made the first act on this page working out which year to pick.
        if (payload.defaultYear) setPaperPeriod(periodFor(payload.defaultYear, null));
      })
      .catch(() => undefined);
    return () => {
      live = false;
    };
  }, []);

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
        title={t('forms.title')}
        lead={t('forms.lead')}
        actions={
          <Link className="btn btn-ghost btn-sm" to="/reports">
            {t('forms.toReports')}
          </Link>
        }
      />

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

      <Card title={t('forms.certs')}>
        <p className="card-lead">{t('forms.certsLead')}</p>
        <div className="paper-row">
          <Link className="paper-btn" to="/equipment">
            <span className="paper-title">{t('cert.form.accredited')}</span>
            <span className="paper-sub mono">F/AD.P/11/03</span>
          </Link>
          <Link className="paper-btn" to="/equipment">
            <span className="paper-title">{t('cert.form.unaccredited')}</span>
            <span className="paper-sub mono">F/AD.P/11/01</span>
          </Link>
          <Link className="paper-btn" to="/equipment">
            <span className="paper-title">{t('cert.form.internal')}</span>
            <span className="paper-sub mono">N/523/4-A</span>
          </Link>
        </div>
        <p className="card-foot">{t('forms.certsGo')}</p>
      </Card>
    </div>
  );
}
