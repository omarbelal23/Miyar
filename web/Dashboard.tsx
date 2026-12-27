import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from './client';
import type { Dashboard as DashboardData } from './types';
import { useAuth } from './auth';
import { useLanguage } from './i18n';
import { Card, EmptyState, ErrorNote, PageHeader } from './ui';
import Skeleton from './Skeleton';
import CalibrationWizard from './CalibrationWizard';

/**
 * A number that arrives instead of appearing.
 *
 * The count runs once, on the first frame the page is drawn, and stops inside a second. It is the
 * only motion on this page besides the bars drawing themselves, and both respect a reader who has
 * asked their system for less motion.
 */
function useCountUp(target: number, ms = 700) {
  const [value, setValue] = useState(0);

  useEffect(() => {
    if (typeof window === 'undefined') return;
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      setValue(target);
      return;
    }
    let raf = 0;
    const started = performance.now();
    const step = (now: number) => {
      const progress = Math.min(1, (now - started) / ms);
      // Ease out: fast at the start, settling on the real figure.
      setValue(Math.round(target * (1 - Math.pow(1 - progress, 3))));
      if (progress < 1) raf = requestAnimationFrame(step);
    };
    raf = requestAnimationFrame(step);
    return () => cancelAnimationFrame(raf);
  }, [target, ms]);

  return value;
}

/** One figure, with what it counts and what it is counted out of, in the same block. */
function Kpi({
  value,
  label,
  of,
  tone,
  to
}: {
  value: number;
  label: string;
  of: string;
  tone?: 'alert' | 'good';
  to?: string;
}) {
  const shown = useCountUp(value);

  const body = (
    <div className={`kpi${tone ? ` is-${tone}` : ''}`}>
      <span className="kpi-num">{shown.toLocaleString()}</span>
      <span className="kpi-label">{label}</span>
      <span className="kpi-of">{of}</span>
    </div>
  );

  return to ? (
    <Link className="kpi-link" to={to}>
      {body}
    </Link>
  ) : (
    body
  );
}

/** Bars start at nothing and grow to their value once, on the first frame. */
function useDrawn() {
  const [drawn, setDrawn] = useState(false);
  useEffect(() => {
    if (typeof window === 'undefined') return;
    if (window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      setDrawn(true);
      return;
    }
    const raf = requestAnimationFrame(() => setDrawn(true));
    return () => cancelAnimationFrame(raf);
  }, []);
  return drawn;
}

export default function Dashboard() {
  const [wizardOpen, setWizardOpen] = useState(false);
  const { t, pick, lang } = useLanguage();
  const { user, isAdmin } = useAuth();

  const [data, setData] = useState<DashboardData | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);
  const [updatedAt, setUpdatedAt] = useState<Date | null>(null);
  const drawn = useDrawn();

  const load = useCallback(async () => {
    setError(null);
    try {
      const overview = await api.dashboard();
      setData(overview);
      setUpdatedAt(new Date());
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const departments = useMemo(() => {
    const withDevices = (data?.departments ?? []).filter((department) => department.total > 0);
    return [...withDevices].sort((a, b) => b.total - a.total);
  }, [data]);

  if (loading) return <Skeleton kind="dashboard" />;
  if (error) return <ErrorNote error={error} onRetry={() => void load()} />;
  if (!data) return null;

  const scope = isAdmin ? t('dash.allDepartments') : pick(user?.departmentNameAr, user?.departmentNameEn);
  const total = data.totalEquipment;
  const recorded = data.recordedEquipment ?? 0;
  const notRecorded = Math.max(0, total - recorded);

  // The department bars show the six biggest, and the rest honestly grouped: a bar chart with
  // eighteen rows is a table with worse labels.
  const topDepartments = departments.slice(0, 6);
  const restDepartments = departments.slice(6);
  const restDevices = restDepartments.reduce((sum, department) => sum + department.total, 0);
  const departmentPeak = Math.max(1, ...departments.map((department) => department.total));

  const trend = data.trend ?? [];
  const trendPeak = Math.max(1, ...trend.map((month) => month.total));
  const trendTotal = trend.reduce((sum, month) => sum + month.total, 0);

  return (
    <>
      <PageHeader
        title={t('dash.title')}
        lead={t('dash2.lead', { scope })}
        actions={
          <div className="dash-actions">
            <button type="button" className="btn btn-primary btn-lg" onClick={() => setWizardOpen(true)}>
              <span className="btn-plus">+</span>
              {t('wiz.open')}
            </button>
            {updatedAt ? (
              <span className="tiny muted">
                {t('dash.updated')}{' '}
                <span dir="ltr">
                  {updatedAt.toLocaleTimeString(lang === 'ar' ? 'ar-EG' : 'en-GB', {
                    hour: '2-digit',
                    minute: '2-digit'
                  })}
                </span>
              </span>
            ) : null}
            {isAdmin ? (
              <Link className="btn btn-ghost btn-sm" to="/data#import">
                {t('dash.import')}
              </Link>
            ) : null}
            <button type="button" className="btn btn-ghost btn-sm" onClick={() => void load()}>
              {t('action.refresh')}
            </button>
          </div>
        }
      />

      {total === 0 ? (
        <Card>
          <EmptyState title={t('dash.emptyTitle')} hint={t('dash.emptyBody')} />
        </Card>
      ) : (
        <div className="dash">
          <section className="kpi-row" aria-label={t('dash3.inventory')}>
            <Kpi
              value={total}
              label={t('dash5.devices')}
              of={t('dash5.acrossDepts', { n: departments.length })}
            />
            <Kpi
              value={recorded}
              label={t('dash5.recorded')}
              of={t('dash5.ofDevices', { n: total })}
              tone={recorded > 0 ? 'good' : undefined}
            />
            <Kpi
              value={data.plannedTotal ?? 0}
              label={t('dash5.planDue', { year: data.planYear ?? 0 })}
              of={t('dash5.planDone', { done: data.executedTotal ?? 0 })}
            />
            <Kpi
              value={data.overdue}
              label={t('dash5.overdue')}
              of={t('dash2.ofCalibrated', { n: recorded })}
              tone={data.overdue > 0 ? 'alert' : undefined}
              to="/equipment?state=overdue"
            />
            <Kpi
              value={data.outOfService}
              label={t('dash5.out')}
              of={t('dash5.ofDevices', { n: total })}
              tone={data.outOfService > 0 ? 'alert' : undefined}
              to="/equipment?state=outOfService"
            />
          </section>

          {/* What the register holds against what the lab owns: one bar, two facts, and the
              denominator printed under it so the proportion can never be read as a score. */}
          <Card title={t('dash5.statusTitle')} className="dash-card">
            <div className="status-bar" role="img" aria-label={`${recorded} / ${total}`}>
              <span
                className="status-fill is-recorded"
                style={{ width: `${drawn ? (total > 0 ? (recorded / total) * 100 : 0) : 0}%` }}
              />
            </div>
            <ul className="status-legend">
              <li>
                <i className="dot is-recorded" />
                <span className="status-name">{t('dash5.statusRecorded')}</span>
                <span className="status-value">{recorded.toLocaleString()}</span>
              </li>
              <li>
                <i className="dot is-empty" />
                <span className="status-name">{t('dash5.statusNotRecorded')}</span>
                <span className="status-value">{notRecorded.toLocaleString()}</span>
              </li>
            </ul>
            <p className="tiny muted status-line">
              {t('dash5.statusLine', { recorded, total })}
            </p>
          </Card>

          <Card title={t('dash5.deptTitle')} className="dash-card">
            <p className="card-lead tiny muted">{t('dash5.deptWhy', { n: departments.length })}</p>
            <ul className="bar-list">
              {topDepartments.map((department) => (
                <li className="bar-item" key={department.departmentId}>
                  <span className="bar-name">{pick(department.nameAr, department.nameEn)}</span>
                  <span className="bar-track">
                    <span
                      className="bar-fill"
                      style={{ width: `${drawn ? (department.total / departmentPeak) * 100 : 0}%` }}
                    />
                  </span>
                  <span className="bar-value">{department.total.toLocaleString()}</span>
                </li>
              ))}
              {restDepartments.length > 0 ? (
                <li className="bar-item is-rest" key="rest">
                  <span className="bar-name">
                    {t('dash5.other')} <span className="muted">({restDepartments.length})</span>
                  </span>
                  <span className="bar-track">
                    <span
                      className="bar-fill"
                      style={{ width: `${drawn ? (restDevices / departmentPeak) * 100 : 0}%` }}
                    />
                  </span>
                  <span className="bar-value">{restDevices.toLocaleString()}</span>
                </li>
              ) : null}
            </ul>
          </Card>

          <Card title={t('dash5.activityTitle')} className="dash-card">
            <p className="card-lead tiny muted">
              {t('dash5.activityWhy', { total: trendTotal, n: trend.length })}
            </p>
            {trendTotal === 0 ? (
              <EmptyState title={t('dash2.recentEmpty')} hint={t('dash2.recentEmptyHint')} />
            ) : (
              <>
                <div className="month-chart" role="img" aria-label={String(trendTotal)}>
                  {trend.map((month) => {
                    if (month.total === 0) {
                      return (
                        <div className="month-col" key={month.month}>
                          <div className="month-track" />
                          <span className="month-label">
                            {new Date(`${month.month}-01T00:00:00Z`).toLocaleDateString(
                              lang === 'ar' ? 'ar-EG' : 'en-GB',
                              { month: 'short', timeZone: 'UTC' }
                            )}
                          </span>
                        </div>
                      );
                    }
                    const height = (month.total / trendPeak) * 100;
                    const passedShare = month.total > 0 ? (month.passed / month.total) * 100 : 0;
                    return (
                      <div className="month-col" key={month.month}>
                        <div className="month-track">
                          <span
                            className="month-bar"
                            style={{ height: `${drawn ? height : 0}%` }}
                            title={`${month.month}: ${month.total}`}
                          >
                            <span className="month-passed" style={{ height: `${passedShare}%` }} />
                          </span>
                        </div>
                        <span className="month-label">
                          {new Date(`${month.month}-01T00:00:00Z`).toLocaleDateString(
                            lang === 'ar' ? 'ar-EG' : 'en-GB',
                            { month: 'short', timeZone: 'UTC' }
                          )}
                        </span>
                      </div>
                    );
                  })}
                </div>
                <div className="trend-legend">
                  <span>
                    <i className="seg-in" />
                    {t('dash5.passed')}
                  </span>
                  <span>
                    <i className="seg-late" />
                    {t('dash5.failed')}
                  </span>
                </div>
              </>
            )}
          </Card>

          <CalibrationWizard
            open={wizardOpen}
            onClose={() => setWizardOpen(false)}
            onRecorded={() => void load()}
          />
        </div>
      )}
    </>
  );
}
