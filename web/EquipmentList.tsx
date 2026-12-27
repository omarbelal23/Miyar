import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import { api } from './client';
import type { Department, Equipment, Paged } from './types';
import { useAuth } from './auth';
import { useLanguage, type MessageKey } from './i18n';
import { formatDate, formatNumber } from './format';
import { Card, EmptyState, ErrorNote, Loading, PageHeader, Pager, StateChip } from './ui';
import Skeleton from './Skeleton';
import { DueText } from './Due';
import { downloadBlob } from './format';

const PAGE_SIZE = 10;

const STATES = ['InService', 'DueSoon', 'Overdue', 'OutOfService', 'NotRecorded'] as const;

const STATE_KEYS: Record<(typeof STATES)[number], MessageKey> = {
  InService: 'state.InService',
  DueSoon: 'state.DueSoon',
  Overdue: 'state.Overdue',
  OutOfService: 'state.OutOfService',
  NotRecorded: 'state.NotRecorded'
};

export default function EquipmentList() {
  const { t, lang, pick } = useLanguage();
  const { isAdmin, user } = useAuth();
  const navigate = useNavigate();
  const [params, setParams] = useSearchParams();

  const search = params.get('q') ?? '';
  const state = params.get('state') ?? '';
  const department = params.get('dept') ?? '';
  const page = Math.max(1, Number(params.get('page') ?? '1') || 1);

  const [draft, setDraft] = useState(search);
  const [data, setData] = useState<Paged<Equipment> | null>(null);
  const [departments, setDepartments] = useState<Department[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);

  useEffect(() => {
    setDraft(search);
  }, [search]);

  const update = useCallback(
    (next: Record<string, string | null>) => {
      const merged = new URLSearchParams(params);
      Object.entries(next).forEach(([key, value]) => {
        if (value === null || value === '') merged.delete(key);
        else merged.set(key, value);
      });
      setParams(merged, { replace: true });
    },
    [params, setParams]
  );

  // Typing is debounced so the list is not refetched on every keystroke.
  useEffect(() => {
    if (draft === search) return;
    const timer = window.setTimeout(() => update({ q: draft.trim() || null, page: '1' }), 350);
    return () => window.clearTimeout(timer);
  }, [draft, search, update]);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const result = await api.listEquipment({
        search: search || undefined,
        state: state || undefined,
        departmentId: department ? Number(department) : undefined,
        page,
        pageSize: PAGE_SIZE
      });
      setData(result);
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, [search, state, department, page]);

  useEffect(() => {
    void load();
  }, [load]);

  useEffect(() => {
    if (!isAdmin) return;
    api
      .listDepartments()
      .then(setDepartments)
      .catch(() => setDepartments([]));
  }, [isAdmin]);

  const scope = useMemo(() => {
    if (!isAdmin) return pick(user?.departmentNameAr, user?.departmentNameEn);
    if (!department) return t('equip.allDepartments');
    const found = departments.find((item) => item.id === Number(department));
    return found ? pick(found.nameAr, found.nameEn) : t('equip.allDepartments');
  }, [isAdmin, department, departments, t, pick, user?.departmentNameAr, user?.departmentNameEn]);

  const total = data?.totalCount;

  return (
    <>
      <PageHeader
        title={t('equip.title')}
        lead={total === undefined ? undefined : t('equip.lead', { n: formatNumber(total, lang), scope })}
        actions={
          <>
            {isAdmin ? (
              <button
                type="button"
                className="btn btn-ghost"
                onClick={async () => downloadBlob(await api.printRegister(), 'miyar-register.pdf')}
              >
                {t('equip.printRegister')}
              </button>
            ) : null}
            <Link className="btn btn-primary" to="/equipment/new">
              {t('equip.new')}
            </Link>
          </>
        }
      />

      <Card>
        <div className="filters">
          <div className="filter filter-grow">
            <input
              className="input"
              type="search"
              placeholder={t('equip.search')}
              value={draft}
              onChange={(event) => setDraft(event.target.value)}
              aria-label={t('equip.search')}
            />
          </div>

          <div className="filter">
            <select
              className="input"
              value={state}
              onChange={(event) => update({ state: event.target.value || null, page: '1' })}
              aria-label={t('equip.state')}
            >
              <option value="">{t('equip.allStates')}</option>
              {STATES.map((value) => (
                <option key={value} value={value}>
                  {t(STATE_KEYS[value])}
                </option>
              ))}
            </select>
          </div>

          {isAdmin ? (
            <div className="filter">
              <select
                className="input"
                value={department}
                onChange={(event) => update({ dept: event.target.value || null, page: '1' })}
                aria-label={t('equip.department')}
              >
                <option value="">{t('equip.allDepartments')}</option>
                {departments.map((item) => (
                  <option key={item.id} value={String(item.id)}>
                    {pick(item.nameAr, item.nameEn)}
                  </option>
                ))}
              </select>
            </div>
          ) : null}

          {search || state || department ? (
            <button
              type="button"
              className="btn btn-ghost"
              onClick={() => {
                setDraft('');
                update({ q: null, state: null, dept: null, page: null });
              }}
            >
              {t('action.clear')}
            </button>
          ) : null}
        </div>

        {error ? <ErrorNote error={error} onRetry={() => void load()} /> : null}
        {loading && !error ? <Skeleton kind="list" rows={9} /> : null}

        {!loading && !error && data ? (
          data.items.length === 0 ? (
            <EmptyState title={t('equip.empty')} hint={t('equip.emptyHint')} />
          ) : (
            <>
              <div className="table-wrap">
                <table className="table table-equipment">
                  <thead>
                    <tr>
                      <th>{t('equip.label')}</th>
                      <th>{t('equip.partNumber')}</th>
                      {isAdmin ? <th>{t('equip.department')}</th> : null}
                      <th>{t('equip.state')}</th>
                      <th>{t('equip.nextDue')}</th>
                      <th aria-hidden="true" />
                    </tr>
                  </thead>
                  <tbody>
                    {data.items.map((device) => (
                      <tr
                        key={device.id}
                        className="row-click"
                        onClick={() => navigate(`/equipment/${device.id}`)}
                      >
                        <td data-label={t('equip.label')}>
                          <Link
                            to={`/equipment/${device.id}`}
                            className="cell-link"
                            onClick={(event) => event.stopPropagation()}
                          >
                            {device.label}
                          </Link>
                          <span className="tiny muted mono block">{device.serialNumber}</span>
                        </td>
                        <td data-label={t('equip.partNumber')} className="mono">
                          {device.partNumber}
                        </td>
                        {isAdmin ? (
                          <td data-label={t('equip.department')}>
                            {pick(device.departmentNameAr, device.departmentNameEn)}
                          </td>
                        ) : null}
                        <td data-label={t('equip.state')}>
                          <StateChip state={device.state} />
                        </td>
                        <td data-label={t('equip.nextDue')}>
                          <span className="block">{formatDate(device.nextDueAtUtc, lang)}</span>
                          <DueText device={device} />
                        </td>
                        <td className="cell-go" aria-hidden="true">
                          ‹
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <Pager
                page={data.page}
                pageSize={data.pageSize}
                totalCount={data.totalCount}
                onPage={(next) => update({ page: String(next) })}
              />
            </>
          )
        ) : null}
      </Card>
    </>
  );
}
