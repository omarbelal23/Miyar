import React, { useCallback, useEffect, useState } from 'react';
import { api } from './client';
import type { AuditEntry } from './types';
import { useLanguage, type MessageKey } from './i18n';
import { formatDateTime, formatDateTime24 } from './format';
import { Card, EmptyState, ErrorNote, Loading, PageHeader, Pager } from './ui';

const PAGE_SIZE = 30;

/**
 * The change trail. It answers the question an auditor actually asks: who changed this record,
 * when, and what did it become. It is read-only by design, and only administrators see it.
 */
export default function Audit() {
  const { t, lang } = useLanguage();

  const [rows, setRows] = useState<AuditEntry[] | null>(null);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [entity, setEntity] = useState('');
  const [action, setAction] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);
  const [exporting, setExporting] = useState(false);
  const [openBatch, setOpenBatch] = useState<string | null>(null);
  const [batchRows, setBatchRows] = useState<Record<string, AuditEntry[]>>({});
  const [batchBusy, setBatchBusy] = useState(false);

  /**
   * A migration is one act. The trail shows it as one line, and opening it fetches the rows behind
   * it - the detail is kept, it is just not what he should read first.
   */
  const toggleBatch = async (batchId: string) => {
    if (openBatch === batchId) {
      setOpenBatch(null);
      return;
    }

    setOpenBatch(batchId);

    if (!batchRows[batchId]) {
      setBatchBusy(true);
      try {
        const rowsForBatch = await api.auditBatch(batchId);
        setBatchRows((current) => ({ ...current, [batchId]: rowsForBatch }));
      } catch (caught) {
        setError(caught);
      } finally {
        setBatchBusy(false);
      }
    }
  };
  const [exported, setExported] = useState<'done' | 'empty' | null>(null);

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

  /**
   * The whole trail, not just the page on screen: an auditor wants the file, and a page of
   * thirty rows is not a file. It reads the same filters, in the same order, and writes a CSV
   * with a byte-order mark so Excel opens the Arabic correctly.
   */
  const exportLog = useCallback(async () => {
    setExporting(true);
    setExported(null);
    try {
      const collected: AuditEntry[] = [];
      let nextPage = 1;
      for (;;) {
        const chunk = await api.listAudit({
          search: search.trim() || undefined,
          entity: entity || undefined,
          action: action || undefined,
          page: nextPage,
          pageSize: 500
        });
        collected.push(...chunk.items);
        if (collected.length >= chunk.totalCount || chunk.items.length === 0 || nextPage >= 10) break;
        nextPage += 1;
      }

      if (collected.length === 0) {
        setExported('empty');
        return;
      }

      const cell = (value: string | null) => `"${(value ?? '').replace(/"/g, '""')}"`;
      const lines = [
        [t('audit.when'), t('audit.who'), t('audit.record'), t('audit.action'), t('audit.change')].map(cell).join(','),
        ...collected.map((row) =>
          [
            cell(formatDateTime24(row.atUtc, lang)),
            cell(row.userEmail ?? t('audit.system')),
            cell(entityLabel(row.entity, t)),
            cell(actionLabel(row.action)),
            cell(row.summary)
          ].join(',')
        )
      ];
      const blob = new Blob(['\ufeff' + lines.join('\r\n')], { type: 'text/csv;charset=utf-8' });
      const url = URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = `miyar-audit-${new Date().toISOString().slice(0, 10)}.csv`;
      link.click();
      URL.revokeObjectURL(url);
      setExported('done');
      window.setTimeout(() => setExported(null), 6000);
    } catch (caught) {
      setError(caught);
    } finally {
      setExporting(false);
    }
  }, [search, entity, action, lang, t]);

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
      <PageHeader
        title={t('audit.title')}
        lead={t('audit.lead', { n: total })}
        actions={
          <button type="button" className="btn btn-primary" onClick={() => void exportLog()} disabled={exporting}>
            {exporting ? t('audit.exporting') : t('audit.export')}
          </button>
        }
      />

      {exported === 'done' ? <div className="toast toast-success" role="status">{t('audit.exported')}</div> : null}
      {exported === 'empty' ? <div className="toast" role="status">{t('audit.exportEmpty')}</div> : null}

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
                {rows.map((row) =>
                  row.isBatch ? (
                    <tr key={row.batchId ?? 'batch'} className="audit-batch">
                      <td colSpan={5}>
                        <div className="audit-batch-head">
                          <span className="nowrap" dir="ltr">
                            {formatDateTime24(row.atUtc, lang)}
                          </span>
                          <span className="chip chip-modified">{t('audit.batchAction')}</span>
                          <strong>{row.summary}</strong>
                          <span className="tiny muted">{t('audit.batchItems', { n: row.itemCount ?? 0 })}</span>
                          <button
                            type="button"
                            className="btn btn-ghost btn-sm"
                            onClick={() => void toggleBatch(row.batchId ?? '')}
                            disabled={batchBusy && openBatch === row.batchId}
                          >
                            {openBatch === row.batchId ? t('audit.batchHide') : t('audit.batchShow')}
                          </button>
                        </div>
                        {openBatch === row.batchId ? (
                          <ul className="audit-batch-list">
                            {(batchRows[row.batchId ?? ''] ?? []).map((detail) => (
                              <li key={detail.id}>
                                <span className="audit-batch-when">{formatDateTime24(detail.atUtc, lang)}</span>
                                <span className="block">
                                  {detail.subject ? <strong>{detail.subject}: </strong> : null}
                                  {detail.summary}
                                </span>
                              </li>
                            ))}
                          </ul>
                        ) : null}
                      </td>
                    </tr>
                  ) : (
                  <tr key={row.id}>
                    <td className="nowrap" dir="ltr" data-label={t('audit.when')}>
                      {formatDateTime24(row.atUtc, lang)}
                    </td>
                    <td className="mono small" dir="ltr" data-label={t('audit.who')}>
                      {row.userEmail ?? t('audit.system')}
                    </td>
                    <td data-label={t('audit.record')}>
                      <span className="table-link">
                        <strong>{entityLabel(row.entity, t)}</strong>
                        {row.entityId ? <span className="table-sub">#{row.entityId}</span> : null}
                      </span>
                    </td>
                    <td data-label={t('audit.action')}>
                      <span className={`chip chip-${row.action.toLowerCase()}`}>{actionLabel(row.action)}</span>
                    </td>
                    <td className="audit-summary" dir="auto" data-label={t('audit.change')}>
                      {row.summary}
                    </td>
                  </tr>
                  )
                )}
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

function entityLabel(entity: string, t: (key: MessageKey) => string): string {
  switch (entity) {
    case 'Equipment':
      return t('audit.kind.equipment');
    case 'Inspection':
      return t('audit.kind.inspection');
    case 'FaultReport':
      return t('audit.kind.fault');
    case 'User':
      return t('audit.kind.user');
    case 'Department':
      return t('audit.kind.department');
    case 'SmtpSettings':
      return t('audit.kind.settings');
    case 'Batch':
      return t('audit.kind.batch');
    case 'InspectionReading':
      return t('audit.kind.reading');
    case 'InspectionSignature':
      return t('audit.kind.signature');
    case 'ReferenceStandard':
      return t('audit.kind.standard');
    case 'DeviceTypeSetting':
      return t('audit.kind.deviceType');
    case 'CertificateTemplate':
    case 'CertificateTemplateSignature':
      return t('audit.kind.template');
    case 'AppSetting':
      return t('audit.kind.appSetting');
    case 'EmployeeComplaint':
      return t('audit.kind.complaint');
    default:
      return entity;
  }
}
