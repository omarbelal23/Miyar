import React, { useCallback, useEffect, useState } from 'react';
import { api } from './client';
import type { AuditEntry } from './types';
import { useLanguage } from './i18n';
import { formatDateTime } from './format';
import { Card, EmptyState, ErrorNote, Loading, PageHeader, Pager } from './ui';

const PAGE_SIZE = 30;

/**
 * The change trail. It answers the question an auditor actually asks: who changed this record,
 * when, and what did it become. It is read-only by design, and only administrators see it.
 */
export default function Audit() {
  const { t, lang, pick } = useLanguage();

  const [rows, setRows] = useState<AuditEntry[] | null>(null);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [entity, setEntity] = useState('');
  const [action, setAction] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await api.listAudit({
        search: search.trim() || undefined,
        entity: entity || undefined,
        action: action || undefined,
        page,
        pageSize: PAGE_SIZE
      });
      setRows(data.items);
      setTotal(data.totalCount);
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, [search, entity, action, page]);

  useEffect(() => {
    void load();
  }, [load]);

  const actionLabel = (value: string) =>
    value === 'Added'
      ? t('audit.added')
      : value === 'Modified'
        ? t('audit.modified')
        : value === 'Deleted'
          ? t('audit.deleted')
          : value;

  return (
    <>
      <PageHeader title={t('audit.title')} lead={t('audit.lead', { n: total })} />

      <Card>
        <div className="toolbar">
          <input
            className="input"
            type="search"
            placeholder={t('audit.searchPlaceholder')}
            value={search}
            onChange={(event) => {
              setPage(1);
              setSearch(event.target.value);
            }}
          />
          <select
            className="input"
            value={entity}
            onChange={(event) => {
              setPage(1);
              setEntity(event.target.value);
            }}
          >
            <option value="">{t('audit.allRecords')}</option>
            <option value="Equipment">{t('audit.entity.equipment')}</option>
            <option value="Inspection">{t('audit.entity.inspection')}</option>
            <option value="FaultReport">{t('audit.entity.fault')}</option>
            <option value="User">{t('audit.entity.user')}</option>
            <option value="Department">{t('audit.entity.department')}</option>
            <option value="SmtpSettings">{t('audit.entity.settings')}</option>
          </select>
          <select
            className="input"
            value={action}
            onChange={(event) => {
              setPage(1);
              setAction(event.target.value);
            }}
          >
            <option value="">{t('audit.allActions')}</option>
            <option value="Added">{t('audit.added')}</option>
            <option value="Modified">{t('audit.modified')}</option>
            <option value="Deleted">{t('audit.deleted')}</option>
          </select>
        </div>

        {error ? <ErrorNote error={error} onRetry={() => void load()} /> : null}
        {loading && rows === null ? <Loading /> : null}

        {rows && rows.length === 0 ? (
          <EmptyState title={t('audit.empty')} hint={t('audit.emptyLead')} />
        ) : null}

        {rows && rows.length > 0 ? (
          <div className="table-wrap">
            <table className="table">
              <thead>
                <tr>
                  <th>{t('audit.when')}</th>
                  <th>{t('audit.who')}</th>
                  <th>{t('audit.record')}</th>
                  <th>{t('audit.action')}</th>
                  <th>{t('audit.change')}</th>
                </tr>
              </thead>
              <tbody>
                {rows.map((row) => (
                  <tr key={row.id}>
                    <td className="nowrap" dir="ltr">
                      {formatDateTime(row.atUtc, lang)}
                    </td>
                    <td className="mono small" dir="ltr">
                      {row.userEmail ?? t('audit.system')}
                    </td>
                    <td>
                      <span className="table-link">
                        <strong>{entityLabel(row.entity, pick)}</strong>
                        {row.entityId ? <span className="table-sub">#{row.entityId}</span> : null}
                      </span>
                    </td>
                    <td>
                      <span className={`chip chip-${row.action.toLowerCase()}`}>{actionLabel(row.action)}</span>
                    </td>
                    <td className="audit-summary" dir="auto">
                      {row.summary}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        ) : null}

        {total > PAGE_SIZE ? (
          <Pager page={page} pageSize={PAGE_SIZE} totalCount={total} onPage={setPage} />
        ) : null}
      </Card>
    </>
  );
}

function entityLabel(entity: string, pick: (ar: string, en: string) => string): string {
  switch (entity) {
    case 'Equipment':
      return pick('جهاز', 'Equipment');
    case 'Inspection':
      return pick('فحص', 'Inspection');
    case 'FaultReport':
      return pick('بلاغ عطل', 'Fault');
    case 'User':
      return pick('مستخدم', 'User');
    case 'Department':
      return pick('قسم', 'Department');
    case 'SmtpSettings':
      return pick('إعدادات البريد', 'Mail settings');
    default:
      return entity;
  }
}
