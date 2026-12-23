import React, { useCallback, useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from './client';
import type { Dashboard as DashboardData, DashboardDevice, Inspection } from './types';
import { useAuth } from './auth';
import { useLanguage } from './i18n';
import { formatDate } from './format';
import { Card, EmptyState, ErrorNote, Loading, PageHeader, StateChip } from './ui';
import CalibrationWizard from './CalibrationWizard';

/** Numbers settle instead of snapping, unless the reader asked for reduced motion. */
function useCountUp(target: number | null, duration = 700): number | null {
  const [value, setValue] = useState<number | null>(target === null ? null : 0);
  const frame = useRef<number | null>(null);

  useEffect(() => {
    if (target === null) {
      setValue(null);
      return;
    }

    const reduced = typeof window !== 'undefined' && window.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
    if (reduced) {
      setValue(target);
      return;
    }

    const start = performance.now();
    const step = (now: number) => {
      const progress = Math.min(1, (now - start) / duration);
      const eased = 1 - Math.pow(1 - progress, 3);
      setValue(Math.round(target * eased));
      if (progress < 1) frame.current = requestAnimationFrame(step);
    };

    frame.current = requestAnimationFrame(step);
    return () => {
      if (frame.current !== null) cancelAnimationFrame(frame.current);
    };
  }, [target, duration]);

  return value;
}

function ComplianceRing({ value, label }: { value: number; label: string }) {
  const radius = 62;
  const circumference = 2 * Math.PI * radius;
  const offset = circumference - (Math.min(100, Math.max(0, value)) / 100) * circumference;

  return (
    <div className="ov-ring">
      <svg viewBox="0 0 150 150" role="img" aria-label={`${value}%`}>
        <circle className="ring-track" cx="75" cy="75" r={radius} />
        <circle
          className="ring-value"
          cx="75"
          cy="75"
          r={radius}
          strokeDasharray={circumference}
          strokeDashoffset={offset}
        />
      </svg>
      <div className="ring-center">
        <span className="ring-number">{Math.round(value)}%</span>
        {/* A percentage of what: without this the reader sees "100%" and has to hunt for the
            caption to learn it is a percentage of one device. */}
        <span className="ring-label">{label}</span>
      </div>
    </div>
  );
}

function DeviceRow({ device }: { device: DashboardDevice }) {
  const { pick, t } = useLanguage();
  const days = device.daysUntilDue;

  return (
    <Link className="row-link" to={`/equipment/${device.id}`}>
      <span className="row-main">
        <span className="row-title mono">{device.label}</span>
        <span className="row-sub">{pick(device.departmentNameAr, device.departmentNameEn)}</span>
      </span>
      <span className="row-side">
        <StateChip state={device.state} />
        <span className={`row-days ${days !== null && days < 0 ? 'is-late' : ''}`}>
          {days === null ? '—' : days < 0 ? t('dash.daysLate', { n: Math.abs(days) }) : t('dash.daysLeft', { n: days })}
        </span>
      </span>
    </Link>
  );
}

function InspectionRow({ inspection }: { inspection: Inspection }) {
  const { t, lang } = useLanguage();
  const date = new Date(inspection.inspectedAtUtc);

  return (
    <Link className="row-link" to={`/equipment/${inspection.equipmentId}`}>
      <span className="row-main">
        <span className="row-title mono">{inspection.equipmentLabel}</span>
        <span className="row-sub">
          {inspection.inspectorName} · <span className="mono">{inspection.certificateNumber}</span>
        </span>
      </span>
      <span className="row-side">
        <span className={`pill ${inspection.passed ? 'pill-ok' : 'pill-danger'}`}>
          {inspection.passed ? t('inspection.passed') : t('inspection.failed')}
        </span>
        <span className="row-days">{formatDate(inspection.inspectedAtUtc, lang)}</span>
      </span>
    </Link>
  );
}

export default function Dashboard() {
  const [wizardOpen, setWizardOpen] = useState(false);
  const { t, pick, lang } = useLanguage();
  const { user, isAdmin } = useAuth();

  const [data, setData] = useState<DashboardData | null>(null);
  const [mine, setMine] = useState<Inspection[] | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);
  const [updatedAt, setUpdatedAt] = useState<Date | null>(null);

  const load = useCallback(async () => {
    setError(null);
    try {
      const [overview, myPage] = await Promise.all([
        api.dashboard(),
        api.listInspections({ mine: true, pageSize: 5 })
      ]);
      setData(overview);
      setMine(myPage.items);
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

  const scope = isAdmin ? t('dash.allDepartments') : pick(user?.departmentNameAr, user?.departmentNameEn);
  const compliance = useCountUp(data ? data.complianceRate : null, 900);
  const attention = data ? data.dueSoon + data.overdue : null;
  const total = useCountUp(data ? data.totalEquipment : null, 700);
  const attentionCount = useCountUp(attention, 760);
  const outCount = useCountUp(data ? data.outOfService : null, 820);

  if (loading) return <Loading label={t('common.loading')} />;
  if (error) return <ErrorNote error={error} onRetry={() => void load()} />;
  if (!data) return null;

  const maxTrend = Math.max(1, ...data.trend.map((month) => month.total));

  return (
    <>
      <PageHeader
        title={t('dash.title')}
        lead={t('dash.lead', { scope })}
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
                  {updatedAt.toLocaleTimeString(lang === 'ar' ? 'ar-EG' : 'en-GB', { hour: '2-digit', minute: '2-digit' })}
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

      {data.totalEquipment === 0 ? (
        <Card>
          <EmptyState title={t('dash.emptyTitle')} hint={t('dash.emptyBody')} />
        </Card>
      ) : (
        <>
          <section className="ov-grid reveal">
            <div className="ov-figure">
              <ComplianceRing
                value={compliance ?? 0}
                label={t('dash.ringOf', { n: data.recordedEquipment ?? 0 })}
              />

              <div className="ov-copy">
                <p className="ov-headline">
                  {attention && attention > 0
                    ? t('dash.headlineAttention', { n: attention })
                    : (data.notRecorded ?? 0) > 0
                      ? t('dash.headlinePartlyRecorded', { n: data.notRecorded ?? 0 })
                      : t('dash.headlineClear')}
                </p>

                <div className="ov-stats">
                  <div className="ov-stat">
                    <span className="ov-num">{total === null ? '—' : total.toLocaleString()}</span>
                    <span className="ov-stat-label">{t('dash.total')}</span>
                  </div>
                  <div className={`ov-stat ${attention ? 'is-alert' : ''}`}>
                    <span className="ov-num">{attentionCount === null ? '—' : attentionCount.toLocaleString()}</span>
                    <span className="ov-stat-label">{t('dash.attentionShort')}</span>
                  </div>
                  <div className={`ov-stat ${data.outOfService ? 'is-alert' : ''}`}>
                    <span className="ov-num">{outCount === null ? '—' : outCount.toLocaleString()}</span>
                    <span className="ov-stat-label">{t('dash.outofservice')}</span>
                  </div>
                  <div className="ov-stat">
                    <span className="ov-num">{data.departments.length.toLocaleString()}</span>
                    <span className="ov-stat-label">{t('dash.departments')}</span>
                  </div>
                </div>

                <p className="tiny" style={{ color: 'rgba(234,243,239,.55)' }}>
                  {t('dash.complianceHint')}
                </p>
                {/* The validity figure has a denominator, and the screen says what it is: a register
                    imported from a plan sheet is not a lab at 0.2%, it is a lab with almost nothing
                    recorded yet. */}
                <p className="tiny" style={{ color: 'rgba(234,243,239,.7)' }}>
                  {t('dash.recordedLine', {
                    recorded: data.recordedEquipment ?? 0,
                    total: data.totalEquipment,
                    missing: data.notRecorded ?? 0
                  })}
                </p>
              </div>
            </div>

            <div className="ov-side">
              <Card title={t('dash.trend')}>
                <div className="trend">
                  {data.trend.map((month) => (
                    <div className={`trend-col ${month.total === 0 ? 'is-empty' : ''}`} key={month.month}>
                      {month.total === 0 ? (
                        <div className="trend-empty" title={t('dash.noInspections')}>
                          <span aria-hidden="true">—</span>
                        </div>
                      ) : (
                        <div className="trend-bars" title={`${month.passed} / ${month.failed}`}>
                          <span
                            className="trend-bar fail"
                            style={{ height: `${(month.failed / maxTrend) * 100}%` }}
                          />
                          <span
                            className="trend-bar pass"
                            style={{ height: `${(month.passed / maxTrend) * 100}%` }}
                          />
                        </div>
                      )}
                      <span className="trend-label">
                        {new Date(`${month.month}-01T00:00:00Z`).toLocaleDateString(lang === 'ar' ? 'ar-EG' : 'en-GB', {
                          month: 'short',
                          timeZone: 'UTC'
                        })}
                      </span>
                    </div>
                  ))}
                </div>
                <div className="trend-legend">
                  <span><i style={{ background: 'var(--accent)' }} />{t('inspection.passed')}</span>
                  <span><i style={{ background: '#d96a5f' }} />{t('inspection.failed')}</span>
                  <span style={{ marginInlineStart: 'auto' }}>
                    {t('dash.passRate')} {data.inspections.last30Days > 0
                      ? `${Math.round((data.inspections.passedLast30Days * 100) / data.inspections.last30Days)}%`
                      : '—'}
                  </span>
                </div>
              </Card>

              <Card title={t('dash.soonest')}>
                {data.dueThisWeekList.length === 0 ? (
                  <EmptyState title={t('dash.thisWeekEmpty')} />
                ) : (
                  <div className="row-list">
                    {data.dueThisWeekList.slice(0, 4).map((device) => (
                      <DeviceRow key={device.id} device={device} />
                    ))}
                  </div>
                )}
              </Card>
            </div>
          </section>

          <Card title={t('dash.deptBreakdown')} className="reveal" style={{ animationDelay: '120ms' }}>
            <div className="dept-list">
              {data.departments.map((department) => (
                <div key={department.departmentId}>
                  <div className="dept-head">
                    <span className="dept-title">{pick(department.nameAr, department.nameEn)}</span>
                    <span className="dept-figure" dir="ltr">
                      {department.total} · {department.complianceRate === null ? '—' : `${department.complianceRate}%`}
                    </span>
                  </div>
                  <div
                    className="dept-stack"
                    role="img"
                    aria-label={`${department.total}`}
                    title={`${t('dash.inservice')} ${department.inService} · ${t('dash.duesoon')} ${department.dueSoon} · ${t('dash.overdue')} ${department.overdue} · ${t('dash.outofservice')} ${department.outOfService}`}
                  >
                    <span className="seg-in" style={{ width: `${(department.inService / department.total) * 100}%` }} />
                    <span className="seg-soon" style={{ width: `${(department.dueSoon / department.total) * 100}%` }} />
                    <span className="seg-late" style={{ width: `${(department.overdue / department.total) * 100}%` }} />
                    <span className="seg-out" style={{ width: `${(department.outOfService / department.total) * 100}%` }} />
                  </div>
                  <div className="dept-scale">
                    <span>0</span>
                    <span>{department.total}</span>
                  </div>
                </div>
              ))}
            </div>
            <div className="trend-legend">
              <span><i className="seg-in" />{t('dash.inservice')}</span>
              <span><i className="seg-soon" />{t('dash.duesoon')}</span>
              <span><i className="seg-late" />{t('dash.overdue')}</span>
              <span><i className="seg-out" />{t('dash.outofservice')}</span>
            </div>
          </Card>

          <div className="dash-columns" style={{ marginTop: 18 }}>
            <Card title={t('dash.outList')}>
              {data.outOfServiceList.length === 0 ? (
                <EmptyState title={t('dash.outEmpty')} />
              ) : (
                <div className="row-list">
                  {data.outOfServiceList.map((device) => (
                    <DeviceRow key={device.id} device={device} />
                  ))}
                </div>
              )}
            </Card>

            <Card title={t('wiz.mine')}>
              {mine === null || mine.length === 0 ? (
                <EmptyState title={t('wiz.mineEmpty')} hint={t('inspection.emptyHint')} />
              ) : (
                <div className="row-list">
                  {mine.map((inspection) => (
                    <InspectionRow key={inspection.id} inspection={inspection} />
                  ))}
                </div>
              )}
            </Card>
          </div>

          <CalibrationWizard
            open={wizardOpen}
            onClose={() => setWizardOpen(false)}
            onRecorded={() => void load()}
          />
        </>
      )}
    </>
  );
}
