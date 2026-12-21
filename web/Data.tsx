import React, { useCallback, useEffect, useState } from 'react';
import { api, type BackupFilePayload, type ImportResultPayload } from './client';
import { useLanguage } from './i18n';
import { downloadBlob, formatDate } from './format';
import { Card, EmptyState, ErrorNote, Loading, Modal, Notice, PageHeader } from './ui';

/**
 * Data: bringing the register in, and keeping a copy of it.
 *
 * Both used to need a developer and a console. Neither should: a lab that cannot load its own
 * register, or take its own backup before a risky change, is a lab that depends on somebody
 * else's calendar. Import says exactly what it did, row by row. Backup puts the copy on the
 * machine and lets it come back, with the destructive path behind an explicit confirmation.
 */
export default function Data() {
  const { t, pick, lang } = useLanguage();

  const [backups, setBackups] = useState<BackupFilePayload[] | null>(null);
  const [error, setError] = useState<unknown>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const [imported, setImported] = useState<ImportResultPayload | null>(null);
  const [importError, setImportError] = useState<unknown>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [restoreTarget, setRestoreTarget] = useState<BackupFilePayload | null>(null);
  const [restoreConfirm, setRestoreConfirm] = useState('');
  const [shrinkConfirm, setShrinkConfirm] = useState(false);
  const [fillOnly, setFillOnly] = useState(false);

  // A backup of a near-empty site and a backup of the register look alike in a list. If the one he
  // picked holds less than half of what the biggest one holds, restoring it would cut the register
  // down, so he has to say so on purpose.
  const largestBackup = Math.max(0, ...(backups ?? []).map((file) => file.devices));
  const shrinks = restoreTarget !== null && largestBackup >= 20 && restoreTarget.devices < largestBackup / 2;

  // The server names the reason with a short code; the words are ours, in his language.
  const skipReason = (reason: string) => {
    switch (reason) {
      case 'noCode':
        return t('data.reason.noCode');
      case 'noDepartment':
        return t('data.reason.noDepartment');
      case 'codeNotInRegister':
        return t('data.reason.codeNotInRegister');
      default:
        return reason;
    }
  };

  const load = useCallback(async () => {
    try {
      setBackups(await api.listBackups());
      setError(null);
    } catch (caught) {
      setError(caught);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  // The dashboard's import button lands here with #import: put the file picker in front of him
  // rather than at the top of a page he then has to read.
  useEffect(() => {
    if (window.location.hash !== '#import') return;
    const input = document.querySelector<HTMLInputElement>('#import input[type=file]');
    document.getElementById('import')?.scrollIntoView({ block: 'start', behavior: 'smooth' });
    input?.focus({ preventScroll: true });
  }, []);

  const runBackup = async () => {
    setBusy('run');
    try {
      const result = await api.runBackup();
      setNotice(t('data.backupDone', { name: result.fileName }));
      await load();
    } catch (caught) {
      setError(caught);
    } finally {
      setBusy(null);
    }
  };

  const upload = async (file: File | null) => {
    if (!file) return;
    setBusy('import');
    setImported(null);
    setImportError(null);
    try {
      setImported(await api.importInventory(file, fillOnly ? 'fill' : 'register'));
    } catch (caught) {
      setImportError(caught);
    } finally {
      setBusy(null);
    }
  };

  const restore = async () => {
    if (!restoreTarget) return;
    setBusy('restore');
    try {
      const result = await api.restoreBackup(restoreTarget.name, true, shrinks);
      setNotice(t('data.restored', { n: Object.values(result.counts).reduce((a, b) => a + b, 0) }));
      setRestoreTarget(null);
      setRestoreConfirm('');
    } catch (caught) {
      setError(caught);
    } finally {
      setBusy(null);
    }
  };

  // A backup of this register is a few kilobytes, and "0.0 MB" on every row reads as an empty
  // file. Say what it actually is.
  const size = (bytes: number) =>
    bytes >= 1024 * 1024 ? `${(bytes / 1024 / 1024).toFixed(1)} MB` : `${Math.max(1, Math.round(bytes / 1024))} KB`;

  return (
    <div className="page page-data">
      <PageHeader title={t('data.title')} lead={t('data.lead')} />

      {notice ? <Notice tone="success">{notice}</Notice> : null}

      <div id="import">
      <Card title={t('data.importTitle')}>
        <p className="card-lead">{t('data.importLead')}</p>
        <label className="check import-fill">
          <input type="checkbox" checked={fillOnly} onChange={(event) => setFillOnly(event.target.checked)} />
          <span>{t('data.fillOnly')}</span>
        </label>

        <label className="drop">
          <input
            type="file"
            accept=".xlsx,.xlsm,.csv"
            onChange={(event) => void upload(event.target.files?.[0] ?? null)}
            disabled={busy !== null}
          />
          <span className="drop-title">{t('data.chooseFile')}</span>
          <span className="drop-sub">{t('data.chooseFileSub')}</span>
        </label>

        {busy === 'import' ? <Loading label={t('data.importing')} /> : null}
        {importError && !imported ? <ErrorNote error={importError} /> : null}

        {imported ? (
          <div className="import-result" id="import-result">
            <p className="import-kind">
              {t('data.kindLine', { kind: t(`data.kind.${imported.kind}`), sheet: imported.sheet ?? '—' })}
            </p>
            <div className="import-counts">
              <span><b className="mono">{imported.rowsRead}</b> {t('data.rowsRead')}</span>
              <span><b className="mono">{imported.created}</b> {t('data.created')}</span>
              <span><b className="mono">{imported.updated}</b> {t('data.updated')}</span>
              <span><b className="mono">{imported.skipped}</b> {t('data.skipped')}</span>
              <span><b className="mono">{imported.departments}</b> {t('data.departments')}</span>
              {imported.kind === 'followup' ? (
                <span><b className="mono">{imported.matched}</b> {t('data.matched')}</span>
              ) : null}
              {imported.executedMarks > 0 ? (
                <span><b className="mono">{imported.executedMarks}</b> {t('data.executedMarks')}</span>
              ) : null}
              {imported.typesFilled > 0 ? (
                <span><b className="mono">{imported.typesFilled}</b> {t('data.typesFilled')}</span>
              ) : null}
            </div>

            {imported.skippedRows.length > 0 ? (
              <>
                <p className="card-foot">{t('data.skippedNote')}</p>
                <div className="import-skips">
                  {imported.skippedRows.map((skip) => (
                    <div className="import-skip" key={`${skip.row}-${skip.code ?? ''}`}>
                      <span className="mono">{t('data.line', { n: skip.row })}</span>
                      <span className="import-skip-reason">{skipReason(skip.reason)}</span>
                      {skip.code || skip.detail ? (
                        <span className="mono muted">{skip.code ?? skip.detail}</span>
                      ) : null}
                    </div>
                  ))}
                </div>
              </>
            ) : null}
            {imported.warnings.length > 0 ? (
              <>
                <p className="card-foot">{t('data.warningsNote', { n: imported.warnings.length })}</p>
                <ul className="warning-list">
                  {imported.warnings.slice(0, 12).map((warning, index) => (
                    <li key={index}>{warning}</li>
                  ))}
                </ul>
              </>
            ) : (
              <p className="card-foot">{t('data.noWarnings')}</p>
            )}
          </div>
        ) : null}
      </Card>
      </div>

      <Card title={t('data.backupTitle')}>
        <p className="card-lead">{t('data.backupLead')}</p>
        <div className="paper-row">
          <button type="button" className="paper-btn" onClick={() => void runBackup()} disabled={busy !== null}>
            <span className="paper-title">{busy === 'run' ? t('data.backingUp') : t('data.backupNow')}</span>
            <span className="paper-sub">{t('data.backupNowSub')}</span>
          </button>
        </div>

        {error ? <ErrorNote error={error} onRetry={() => void load()} /> : null}
        {!backups && !error ? <Loading label={t('common.loading')} /> : null}

        {backups ? (
          backups.length === 0 ? (
            <EmptyState title={t('data.noBackups')} hint={t('data.noBackupsHint')} />
          ) : (
            <div className="row-list">
              {backups.map((file) => (
                <div className="row-link is-static" key={file.name}>
                  <span className="row-main">
                    <span className="row-title mono">{file.name}</span>
                    <span className="row-sub">
                      {formatDate(file.modifiedUtc, lang)} · {size(file.bytes)} ·{' '}
                      {t('data.backupHolds', { devices: file.devices, inspections: file.inspections })}
                      {file.protected ? <span className="tag tag-quiet">{t('data.backupProtected')}</span> : null}
                    </span>
                  </span>
                  <span className="row-side row-actions">
                    <button
                      type="button"
                      className="btn btn-ghost btn-sm"
                      onClick={async () => downloadBlob(await api.downloadBackup(file.name), file.name)}
                    >
                      {t('data.download')}
                    </button>
                    <button
                      type="button"
                      className="btn btn-ghost btn-sm"
                      onClick={() => {
                        setRestoreTarget(file);
                        setRestoreConfirm('');
                        setShrinkConfirm(false);
                      }}
                    >
                      {t('data.restore')}
                    </button>
                  </span>
                </div>
              ))}
            </div>
          )
        ) : null}
      </Card>

      {restoreTarget ? (
        <Modal open title={t('data.restoreTitle')} onClose={() => setRestoreTarget(null)}>
          <p>{t('data.restoreWarn', { name: restoreTarget.name })}</p>
          <p className="card-foot">
            {t('data.backupHolds', { devices: restoreTarget.devices, inspections: restoreTarget.inspections })}
          </p>
          {shrinks ? (
            <div className="notice notice-danger">
              <p>{t('data.restoreShrink', { incoming: restoreTarget.devices, current: largestBackup })}</p>
              <label className="check">
                <input type="checkbox" checked={shrinkConfirm} onChange={(event) => setShrinkConfirm(event.target.checked)} />
                <span>{t('data.restoreShrinkConfirm')}</span>
              </label>
            </div>
          ) : null}
          <p className="card-foot">{t('data.restoreType')}</p>
          <input
            className="input"
            value={restoreConfirm}
            onChange={(event) => setRestoreConfirm(event.target.value)}
            placeholder={t('data.restoreWord')}
          />
          <div className="modal-actions">
            <button type="button" className="btn btn-ghost" onClick={() => setRestoreTarget(null)}>
              {t('action.cancel')}
            </button>
            <button
              type="button"
              className="btn btn-danger"
              disabled={
                restoreConfirm.trim() !== pick('استرجاع', 'restore') || busy !== null || (shrinks && !shrinkConfirm)
              }
              onClick={() => void restore()}
            >
              {t('data.restoreDo')}
            </button>
          </div>
        </Modal>
      ) : null}
    </div>
  );
}
