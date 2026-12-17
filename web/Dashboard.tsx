import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from './client';
import type { CalibrationState, Department, Equipment } from './types';
import { useAuth } from './auth';
import { useLanguage } from './i18n';
import { formatNumber } from './format';
import { Card, EmptyState, ErrorNote, Loading, PageHeader, StateChip } from './ui';

/** Mirrors Equipment.DueSoonWindowDays in the API: "due soon" is a fixed window, not a guess. */
const DUE_SOON_WINDOW_DAYS = 30;

type Counts = Record<'total' | CalibrationState, number | null>;

const EMPTY_COUNTS: Counts = {
  total: null,
  InService: null,
  DueSoon: null,
  Overdue: null,
  OutOfService: null
};

export default function Dashboard() {
  const { t, lang, pick } = useLanguage();
  const { user, isAdmin } = useAuth();

  const [counts, setCounts] = useState<Counts>(EMPTY_COUNTS);
  const [departments, setDepartments] = useState<Department[]>([]);
  const [userCount, setUserCount] = useState<number | null>(null);
  const [attention, setAttention] = useState<Equipment[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [total, inService, dueSoon, overdue, outOfService, departmentList, attentionPage] =
        await Promise.all([
          api.listEquipment({ page: 1, pageSize: 1 }),
          api.listEquipment({ page: 1, pageSize: 1, state: 'InService' }),
          api.listEquipment({ page: 1, pageSize: 1, state: 'DueSoon' }),
          api.listEquipment({ page: 1, pageSize: 1, state: 'Overdue' }),
          api.listEquipment({ page: 1, pageSize: 1, state: 'OutOfService' }),
          api.listDepartments(),
          api.listEquipment({ page: 1, pageSize: 5, state: 'Overdue' })
        ]);

      setCounts({
        total: total.totalCount,
        InService: inService.totalCount,
        DueSoon: dueSoon.totalCount,
        Overdue: overdue.totalCount,
        OutOfService: outOfService.totalCount
      });
      setDepartments(departmentList);
      setAttention(attentionPage.items);

      if (isAdmin) {
        const users = await api.listUsers({ page: 1, pageSize: 1 });
        setUserCount(users.totalCount);
      }
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, [isAdmin]);

  useEffect(() => {
    void load();
  }, [load]);

  const scope = isAdmin
    ? t('dash.allDepartments')
    : pick(user?.departmentNameAr, user?.departmentNameEn);

  const statCards: Array<{ key: keyof Counts; label: string; state?: CalibrationState; tone: string }> = [
    { key: 'total', label: t('dash.total'), tone: 'total' },
    { key: 'InService', label: t('dash.inservice'), state: 'InService', tone: 'ok' },
    { key: 'DueSoon', label: t('dash.duesoon'), state: 'DueSoon', tone: 'warn' },
    { key: 'Overdue', label: t('dash.overdue'), state: 'Overdue', tone: 'danger' },
    { key: 'OutOfService', label: t('dash.outofservice'), state: 'OutOfService', tone: 'muted' }
  ];

  return (
    <>
      <PageHeader
        title={t('dash.title')}
        lead={t('dash.lead', { scope })}
        actions={
          <button type="button" className="btn btn-ghost" onClick={() => void load()} disabled={loading}>
            {t('action.refresh')}
          </button>
        }
      />

      {error ? <ErrorNote error={error} onRetry={() => void load()} /> : null}
      {loading && !error ? <Loading /> : null}

      {!loading && !error ? (
        <>
          <div className="stat-grid">
            {statCards.map((card) => (
              <Link
                key={card.key}
                to={card.state ? `/equipment?state=${card.state}` : '/equipment'}
                className={`stat stat-${card.tone}`}
              >
                <span className="stat-label">{card.label}</span>
                <span className="stat-value">{formatNumber(counts[card.key] ?? 0, lang)}</span>
              </Link>
            ))}
          </div>

          <p className="tiny muted stat-note">{t('dash.dueWindow', { n: DUE_SOON_WINDOW_DAYS })}</p>

          <div className="dash-columns">
            <Card title={t('dash.attention')}>
              {attention.length === 0 ? (
                <EmptyState title={t('dash.attentionEmpty')} />
              ) : (
                <ul className="attention-list">
                  {attention.map((device) => (
                    <li key={device.id}>
                      <Link to={`/equipment/${device.id}`} className="attention-item">
                        <span className="attention-main">
                          <span className="attention-label">{device.label}</span>
                          <span className="tiny muted mono">{device.serialNumber}</span>
                        </span>
                        <span className="attention-side">
                          <span className="tiny muted">{pick(device.departmentNameAr, device.departmentNameEn)}</span>
                          <StateChip state={device.state} />
                        </span>
                      </Link>
                    </li>
                  ))}
                </ul>
              )}
            </Card>

            {isAdmin ? (
              <Card
                title={t('dash.byDepartment')}
                actions={
                  userCount === null ? null : (
                    <span className="tiny muted">
                      {t('dash.users')}: {formatNumber(userCount, lang)}
                    </span>
                  )
                }
              >
                <div className="table-wrap">
                  <table className="table">
                    <thead>
                      <tr>
                        <th>{t('dept.title')}</th>
                        <th className="num">{t('dept.equipment')}</th>
                        <th className="num">{t('dept.users')}</th>
                      </tr>
                    </thead>
                    <tbody>
                      {departments.map((department) => (
                        <tr key={department.id}>
                          <td data-label={t('dept.title')}>
                            <span className="cell-strong">{pick(department.nameAr, department.nameEn)}</span>
                            <span className="tiny muted mono"> {department.code}</span>
                          </td>
                          <td data-label={t('dept.equipment')} className="num">
                            {formatNumber(department.equipmentCount, lang)}
                          </td>
                          <td data-label={t('dept.users')} className="num">
                            {formatNumber(department.userCount, lang)}
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              </Card>
            ) : (
              <Card title={t('dash.yourDepartment')}>
                <p className="body-text">{scope}</p>
                <dl className="field-grid compact">
                  <div className="field-row">
                    <dt>{t('dash.total')}</dt>
                    <dd>{formatNumber(counts.total ?? 0, lang)}</dd>
                  </div>
                  <div className="field-row">
                    <dt>{t('dash.duesoon')}</dt>
                    <dd>{formatNumber(counts.DueSoon ?? 0, lang)}</dd>
                  </div>
                  <div className="field-row">
                    <dt>{t('dash.overdue')}</dt>
                    <dd>{formatNumber(counts.Overdue ?? 0, lang)}</dd>
                  </div>
                </dl>
              </Card>
            )}
          </div>
        </>
      ) : null}
    </>
  );
}
