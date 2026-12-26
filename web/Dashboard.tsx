import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from './client';
import type { Dashboard as DashboardData, DashboardDevice, Inspection } from './types';
import { useAuth } from './auth';
import { useLanguage } from './i18n';
import { formatDate } from './format';
import { Card, EmptyState, ErrorNote, Loading, PageHeader, StateChip } from './ui';
import CalibrationWizard from './CalibrationWizard';

/**
 * One figure, and the sentence that makes it mean something.
 *
 * A number on this page is only allowed here if it can say, in the same breath, what it counts
 * and what it is counted out of. "100%" alone was the complaint, and it was right: a percentage
 * with no denominator is a decoration.
 */
function Figure({
  value,
  title,
  why,
  of,
  tone,
  to
}: {
  value: number | null;
  title: string;
  why: string;
  of?: string;
  tone?: 'alert' | 'good';
  to?: string;
}) {
  const body = (
    <div className={`fig${tone ? ` is-${tone}` : ''}`}>
      <span className="fig-top">
        <span className="fig-num">{value === null ? '—' : value.toLocaleString()}</span>
        {of ? <span className="fig-of">{of}</span> : null}
      </span>
      <span className="fig-title">{title}</span>
      <span className="fig-why">{why}</span>
    </div>
  );

  return to ? (
    <Link className="fig-link" to={to}>
      {body}
    </Link>
  ) : (
    body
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
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);
  const [updatedAt, setUpdatedAt] = useState<Date | null>(null);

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

  if (loading) return <Loading label={t('common.loading')} />;
  if (error) return <ErrorNote error={error} onRetry={() => void load()} />;
  if (!data) return null;

  const scope = isAdmin ? t('dash.allDepartments') : pick(user?.departmentNameAr, user?.departmentNameEn);
  const total = data.totalEquipment;
  const calibrated = data.recordedEquipment ?? 0;
  const notRecorded = data.notRecorded ?? 0;
  const share = total > 0 ? Math.round((calibrated * 1000) / total) / 10 : 0;
  const withDevices = data.departments.filter((department) => department.total > 0);
  const planYear = data.planYear ?? 0;
  const planned = data.plannedTotal ?? 0;
  const executed = data.executedTotal ?? 0;
  const planLoaded = (data.planLoaded ?? false) && planned > 0;
  // The gap is the plan minus what was actually recorded against it. Never negative: a lab that
  // calibrated more than the plan asked is not "minus five behind".
  const gap = Math.max(0, planned - executed);
  const attention = data.dueSoon + data.overdue;
  const attentionList = [...data.outOfServiceList, ...data.dueThisWeekList].filter(
    (device, index, all) => all.findIndex((other) => other.id === device.id) === index
  );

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

      {total === 0 ? (
        <Card>
          <EmptyState title={t('dash.emptyTitle')} hint={t('dash.emptyBody')} />
        </Card>
      ) : (
        <>
          {/* The gap first: the plan says what is due, the record says what was done, and the
              distance between them is the one thing the head of the lab needs on opening. */}
          <section className={`gap-card${planLoaded && gap > 0 ? ' is-alert' : ''}`}>
            {planLoaded ? (
              <>
                <div className="gap-head">
                  <h2>{t('dash3.gapTitle')}</h2>
                  <span className="tiny muted">{t('dash3.gapOf', { total: planned, year: planYear })}</span>
                </div>
                <div className="gap-body">
                  <div className="gap-figure">
                    <span className="gap-num">{gap.toLocaleString()}</span>
                    <span className="gap-say">{t('dash3.gapLine', { year: planYear })}</span>
                  </div>
                  <div className="gap-executed">
                    <span className="gap-exec-num">{executed.toLocaleString()}</span>
                    <span className="gap-exec-say">{t('dash3.executedLabel', { year: planYear })}</span>
                  </div>
                </div>
                <div className="gap-bar" role="img" aria-label={`${executed} / ${planned}`}>
                  <span style={{ width: `${planned > 0 ? (executed / planned) * 100 : 0}%` }} />
                </div>
              </>
            ) : (
              <div className="gap-head">
                <h2>{t('dash3.planMissing')}</h2>
                <p className="tiny muted">{t('dash3.planMissingWhy')}</p>
              </div>
            )}
          </section>

          <section className="fig-section">
            <h2 className="fig-heading">{t('dash3.inventory')}</h2>
            <div className="fig-grid">
              <Figure value={total} title={t('dash2.total')} why={t('dash2.totalWhy')} />
              <Figure
                value={withDevices.length}
                of={t('dash2.ofDepartments', { n: data.departments.length })}
                title={t('dash2.departments')}
                why={t('dash2.departmentsWhy')}
              />
              <Figure
                value={data.byType?.length ?? null}
                title={t('dash3.types')}
                why={(data.byType ?? []).slice(0, 3).map((type) => `${type.deviceType} (${type.total})`).join(' · ')}
              />
              <Figure
                value={calibrated}
                of={t('dash2.ofTotal', { n: total })}
                title={t('dash2.recorded')}
                why={t('dash2.recordedWhy', { share })}
                tone={calibrated > 0 ? 'good' : undefined}
              />
            </div>
          </section>

          {planLoaded ? (
            <Card title={t('dash3.planTitle', { year: planYear })}>
              <div className="plan-chart">
                {(data.planByMonth ?? []).map((month) => {
                  const peak = Math.max(1, ...(data.planByMonth ?? []).map((row) => row.planned));
                  return (
                    <div className="plan-col" key={month.month}>
                      <span className="plan-count">{month.planned || ''}</span>
                      <div className="plan-track">
                        <span className="plan-planned" style={{ height: `${(month.planned / peak) * 100}%` }} />
                        <span className="plan-done" style={{ height: `${(month.executed / peak) * 100}%` }} />
                      </div>
                      <span className="plan-month">
                        {new Date(Date.UTC(planYear, month.month - 1, 1)).toLocaleDateString(
                          lang === 'ar' ? 'ar-EG' : 'en-GB',
                          { month: 'short', timeZone: 'UTC' }
                        )}
                      </span>
                    </div>
                  );
                })}
              </div>
              <div className="trend-legend">
                <span><i className="seg-soon" />{t('dash3.planPlanned')}</span>
                <span><i className="seg-in" />{t('dash3.planExecuted')}</span>
              </div>
              <p className="tiny muted" style={{ marginTop: 8 }}>{t('dash3.planNote')}</p>
            </Card>
          ) : null}

          <section className="fig-section" style={{ marginTop: 18 }}>
            <h2 className="fig-heading">{t('dash3.executed')}</h2>
            <div className="fig-grid">
              <Figure value={data.inspections.last30Days} title={t('dash2.last30')} why={t('dash2.last30Why')} />
              <Figure
                value={executed}
                of={t('dash2.ofPlanned', { n: planned })}
                title={t('dash3.executedLabel', { year: planYear })}
                why={t('dash3.executedWhy', { year: planYear })}
              />
              <Figure
                value={data.overdue}
                of={t('dash2.ofCalibrated', { n: calibrated })}
                title={t('dash2.overdue')}
                why={t('dash2.overdueWhy')}
                tone={data.overdue > 0 ? 'alert' : undefined}
                to="/equipment?state=overdue"
              />
              <Figure
                value={data.outOfService}
                of={t('dash2.ofTotal', { n: total })}
                title={t('dash2.outOfService')}
                why={t('dash2.outOfServiceWhy')}
                tone={data.outOfService > 0 ? 'alert' : undefined}
                to="/equipment?state=outOfService"
              />
            </div>
          </section>

          <div className="dash-columns">
            <Card title={t('dash2.listTitle')}>
              {attentionList.length === 0 ? (
                <EmptyState title={t('dash2.listEmpty')} hint={t('dash2.listEmptyHint', { n: notRecorded })} />
              ) : (
                <div className="row-list">
                  {attentionList.slice(0, 8).map((device) => (
                    <DeviceRow key={device.id} device={device} />
                  ))}
                </div>
              )}
            </Card>

            <Card title={t('dash2.recentTitle')}>
              {data.recentInspections.length === 0 ? (
                <EmptyState title={t('dash2.recentEmpty')} hint={t('dash2.recentEmptyHint')} />
              ) : (
                <div className="row-list">
                  {data.recentInspections.slice(0, 5).map((inspection) => (
                    <InspectionRow key={inspection.id} inspection={inspection} />
                  ))}
                </div>
              )}
            </Card>
          </div>

          {/* Every number in this table answers a different question, and a zero in one of them
              is not the same fact as a zero in another: nothing planned is not nothing overdue, and
              nothing recorded is not nothing due. A bare 0 let all three look identical, so each
              zero carries the sentence that explains it. */}
          <Card title={t('dash2.deptTitle')} style={{ marginTop: 18 }}>
            <p className="muted small" dir="auto">
              {t('dash2.deptLead', { n: data.dueSoonWindowDays ?? 60 })}
            </p>
            <div className="dept-table" role="table">
              <div className="dept-table-head" role="row">
                <span role="columnheader">{t('dash2.deptName')}</span>
                <span role="columnheader">{t('dash2.deptDevices')}</span>
                <span role="columnheader">{t('dash2.deptPlanned')}</span>
                <span role="columnheader">{t('dash2.deptRecorded')}</span>
                <span role="columnheader">{t('dash2.deptNotRecorded')}</span>
                <span role="columnheader">{t('dash2.deptOverdue')}</span>
                <span role="columnheader">{t('dash2.deptDueSoon', { n: data.dueSoonWindowDays ?? 60 })}</span>
              </div>
              {data.departments.map((department) => {
                const recorded = department.total - (department.notRecorded ?? 0);
                const inPlan = department.planned ?? 0;
                return (
                  <div className="dept-table-row" role="row" key={department.departmentId}>
                    <span role="cell">{pick(department.nameAr, department.nameEn)}</span>
                    <span role="cell" className="mono" data-label={t('dash2.deptDevices')}>{department.total.toLocaleString()}</span>
                    <span role="cell" className="mono" data-label={t('dash2.deptPlanned')}>
                      {inPlan > 0 ? inPlan.toLocaleString() : <span className="dept-zero">{t('dash2.zeroPlanned')}</span>}
                    </span>
                    <span role="cell" className="mono" data-label={t('dash2.deptRecorded')}>
                      {recorded > 0 ? recorded.toLocaleString() : <span className="dept-zero">{t('dash2.zeroRecorded')}</span>}
                    </span>
                    <span role="cell" className="mono" data-label={t('dash2.deptNotRecorded')}>
                      {(department.notRecorded ?? 0) > 0 ? (department.notRecorded ?? 0).toLocaleString() : <span className="dept-zero">{t('dash2.zeroNotRecorded')}</span>}
                    </span>
                    <span role="cell" className={`mono${department.overdue > 0 ? ' is-late' : ''}`} data-label={t('dash2.deptOverdue')}>
                      {department.overdue > 0 ? department.overdue.toLocaleString() : <span className="dept-zero">{t('dash2.zeroOverdue')}</span>}
                    </span>
                    <span role="cell" className="mono" data-label={t('dash2.deptDueSoon', { n: data.dueSoonWindowDays ?? 60 })}>
                      {department.dueSoon > 0 ? department.dueSoon.toLocaleString() : <span className="dept-zero">{t('dash2.zeroDueSoon')}</span>}
                    </span>
                  </div>
                );
              })}
              <div className="dept-table-row is-total" role="row">
                <span role="cell">{t('dash2.deptTotal')}</span>
                <span role="cell" className="mono" data-label={t('dash2.deptDevices')}>{total.toLocaleString()}</span>
                <span role="cell" className="mono" data-label={t('dash2.deptPlanned')}>{planned.toLocaleString()}</span>
                <span role="cell" className="mono" data-label={t('dash2.deptRecorded')}>{calibrated.toLocaleString()}</span>
                <span role="cell" className="mono" data-label={t('dash2.deptNotRecorded')}>{notRecorded.toLocaleString()}</span>
                <span role="cell" className="mono" data-label={t('dash2.deptOverdue')}>
                  {data.overdue > 0 ? data.overdue.toLocaleString() : <span className="dept-zero">{t('dash2.zeroOverdue')}</span>}
                </span>
                <span role="cell" className="mono" data-label={t('dash2.deptDueSoon', { n: data.dueSoonWindowDays ?? 60 })}>
                  {data.dueSoon > 0 ? data.dueSoon.toLocaleString() : <span className="dept-zero">{t('dash2.zeroDueSoon')}</span>}
                </span>
              </div>
            </div>
          </Card>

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
