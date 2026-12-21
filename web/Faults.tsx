import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from './client';
import type { Equipment, Fault } from './types';
import { useLanguage } from './i18n';
import { formatDate } from './format';
import { Card, EmptyState, ErrorNote, Field, Loading, Modal, PageHeader, Pager } from './ui';

const PAGE_SIZE = 20;

/**
 * Fault reports: what is broken right now, and what has been fixed. A report stays open until
 * someone closes it with a note, so the open list is the lab's real to-do.
 */
export default function Faults() {
  const { t, lang, pick } = useLanguage();

  const [rows, setRows] = useState<Fault[] | null>(null);
  const [total, setTotal] = useState(0);
  const [page, setPage] = useState(1);
  const [status, setStatus] = useState('open');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);

  const [devices, setDevices] = useState<Equipment[]>([]);
  const [createOpen, setCreateOpen] = useState(false);
  const [closing, setClosing] = useState<Fault | null>(null);
  const [busy, setBusy] = useState(false);
  const [formError, setFormError] = useState<unknown>(null);
  const [equipmentId, setEquipmentId] = useState<number | ''>('');
  const [description, setDescription] = useState('');
  const [severity, setSeverity] = useState('Medium');
  const [resolution, setResolution] = useState('');

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const data = await api.listFaults({ status: status || undefined, page, pageSize: PAGE_SIZE });
      setRows(data.items);
      setTotal(data.totalCount);
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, [status, page]);

  useEffect(() => {
    void load();
  }, [load]);

  useEffect(() => {
    api.listEquipment({ page: 1, pageSize: 200 }).then((data) => setDevices(data.items)).catch(() => setDevices([]));
  }, []);

  const create = async (event: React.FormEvent) => {
    event.preventDefault();
    if (equipmentId === '') return;
    setBusy(true);
    setFormError(null);
    try {
      await api.createFault({ equipmentId: Number(equipmentId), description: description.trim(), severity });
      setCreateOpen(false);
      setDescription('');
      setEquipmentId('');
      setPage(1);
      await load();
    } catch (caught) {
      setFormError(caught);
    } finally {
      setBusy(false);
    }
  };

  const close = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!closing) return;
    setBusy(true);
    setFormError(null);
    try {
      await api.closeFault(closing.id, { resolution: resolution.trim() || null });
      setClosing(null);
      setResolution('');
      await load();
    } catch (caught) {
      setFormError(caught);
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <PageHeader
        title={t('fault.title')}
        lead={t('fault.lead', { n: total })}
        actions={
          <button type="button" className="btn btn-primary" onClick={() => setCreateOpen(true)}>
            {t('fault.report')}
          </button>
        }
      />

      <Card>
        <div className="toolbar">
          <select className="input" value={status} onChange={(event) => { setPage(1); setStatus(event.target.value); }}>
            <option value="open">{t('fault.open')}</option>
            <option value="closed">{t('fault.closed')}</option>
            <option value="">{t('fault.all')}</option>
          </select>
        </div>

        {error ? <ErrorNote error={error} onRetry={() => void load()} /> : null}
        {loading && rows === null ? <Loading /> : null}
        {rows && rows.length === 0 ? (
          <EmptyState
            title={t('fault.empty')}
            hint={t('fault.emptyHint')}
            action={
              <button type="button" className="btn btn-primary" onClick={() => setCreateOpen(true)}>
                {t('fault.report')}
              </button>
            }
          />
        ) : null}

        {rows && rows.length > 0 ? (
          <>
            <div className="row-list">
              {rows.map((fault) => (
                <div className="row-link" key={fault.id}>
                  <span className="row-main">
                    <span className="row-title">
                      <Link to={`/equipment/${fault.equipmentId}`} className="mono">{fault.equipmentLabel}</Link>
                      <span className={`pill ${fault.isClosed ? 'pill-ok' : 'pill-danger'}`} style={{ marginInlineStart: 8 }}>
                        {fault.isClosed ? t('fault.closed') : t('fault.open')}
                      </span>
                    </span>
                    <span className="row-sub">{fault.description}</span>
                    <span className="row-sub">
                      {fault.reportedByName} · {formatDate(fault.reportedAtUtc, lang)}
                      {fault.closedByName ? ` · ${t('fault.closedBy')} ${fault.closedByName}` : ''}
                    </span>
                  </span>
                  <span className="row-side">
                    <span className="row-days">{t('fault.daysOpen', { n: fault.daysOpen })}</span>
                    {!fault.isClosed ? (
                      <button type="button" className="btn btn-ghost btn-sm" onClick={() => { setClosing(fault); setResolution(''); }}>
                        {t('fault.close')}
                      </button>
                    ) : null}
                  </span>
                </div>
              ))}
            </div>
            <Pager page={page} pageSize={PAGE_SIZE} totalCount={total} onPage={(next) => setPage(next)} />
          </>
        ) : null}
      </Card>

      <Modal open={createOpen} title={t('fault.report')} onClose={() => setCreateOpen(false)}>
        <form onSubmit={create} className="form-stack">
          {formError ? <ErrorNote error={formError} /> : null}
          <Field label={t('inspection.device')}>
            <select className="input" value={equipmentId} onChange={(event) => setEquipmentId(event.target.value === '' ? '' : Number(event.target.value))} required>
              <option value="">—</option>
              {devices.map((device) => (
                <option key={device.id} value={device.id}>
                  {device.label} · {pick(device.departmentNameAr, device.departmentNameEn)}
                </option>
              ))}
            </select>
          </Field>
          <Field label={t('fault.severity')}>
            <select className="input" value={severity} onChange={(event) => setSeverity(event.target.value)}>
              <option value="Low">{t('fault.low')}</option>
              <option value="Medium">{t('fault.medium')}</option>
              <option value="High">{t('fault.high')}</option>
            </select>
          </Field>
          <Field label={t('fault.description')}>
            <textarea className="input" rows={4} maxLength={2000} value={description} onChange={(event) => setDescription(event.target.value)} required />
          </Field>
          <div className="form-actions">
            <button type="button" className="btn btn-ghost" onClick={() => setCreateOpen(false)}>{t('action.cancel')}</button>
            <button type="submit" className="btn btn-primary" disabled={busy}>{busy ? t('common.loading') : t('action.save')}</button>
          </div>
        </form>
      </Modal>

      <Modal open={closing !== null} title={t('fault.close')} onClose={() => setClosing(null)}>
        <form onSubmit={close} className="form-stack">
          {formError ? <ErrorNote error={formError} /> : null}
          <p className="page-lead">{closing?.description}</p>
          <Field label={t('fault.resolution')}>
            <textarea className="input" rows={3} maxLength={2000} value={resolution} onChange={(event) => setResolution(event.target.value)} />
          </Field>
          <div className="form-actions">
            <button type="button" className="btn btn-ghost" onClick={() => setClosing(null)}>{t('action.cancel')}</button>
            <button type="submit" className="btn btn-primary" disabled={busy}>{busy ? t('common.loading') : t('action.save')}</button>
          </div>
        </form>
      </Modal>
    </>
  );
}
