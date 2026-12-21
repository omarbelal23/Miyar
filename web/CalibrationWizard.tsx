import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { api } from './client';
import type { Equipment, Inspection } from './types';
import { useLanguage } from './i18n';
import { downloadBlob, formatPlainDate } from './format';
import DateField from './DateField';
import { ErrorNote, Modal } from './ui';

type Step = 1 | 2 | 3 | 'done';

/**
 * Recording a calibration, in three steps a stranger can follow:
 * which device, what happened, then one button. The server still owns the rules
 * (a pass recalibrates, a fail takes the device out of service); this only asks.
 */
export default function CalibrationWizard({
  open,
  onClose,
  onRecorded,
  initialEquipment
}: {
  open: boolean;
  onClose: () => void;
  onRecorded?: () => void;
  /** Opened from a device page: the device is already known, so the flow starts at the result. */
  initialEquipment?: Equipment | null;
}) {
  const { t, lang, pick } = useLanguage();

  const [step, setStep] = useState<Step>(1);
  const [query, setQuery] = useState('');
  const [results, setResults] = useState<Equipment[] | null>(null);
  const [device, setDevice] = useState<Equipment | null>(null);
  const [passed, setPassed] = useState(true);
  const [validityDays, setValidityDays] = useState(365);
  const [inspectedAt, setInspectedAt] = useState(() => new Date().toISOString().slice(0, 10));
  const [notes, setNotes] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [created, setCreated] = useState<Inspection | null>(null);

  const reset = useCallback(() => {
    setStep(initialEquipment ? 2 : 1);
    setQuery('');
    setResults(null);
    setDevice(initialEquipment ?? null);
    setPassed(true);
    setValidityDays(initialEquipment?.calibrationIntervalDays || 365);
    setInspectedAt(new Date().toISOString().slice(0, 10));
    setNotes('');
    setError(null);
    setCreated(null);
    setBusy(false);
  }, [initialEquipment]);

  useEffect(() => {
    if (!open) reset();
  }, [open, reset]);

  useEffect(() => {
    if (!open || step !== 1) return;
    let live = true;
    const handle = window.setTimeout(async () => {
      try {
        const page = await api.listEquipment({ search: query.trim() || undefined, page: 1, pageSize: 8 } as never);
        if (live) setResults(page.items);
      } catch {
        if (live) setResults([]);
      }
    }, 220);
    return () => {
      live = false;
      window.clearTimeout(handle);
    };
  }, [open, step, query]);

  const choose = (row: Equipment) => {
    setDevice(row);
    setValidityDays(row.calibrationIntervalDays || 365);
    setStep(2);
  };

  const save = async () => {
    if (!device) return;
    setBusy(true);
    setError(null);
    try {
      const row = await api.createInspection({
        equipmentId: device.id,
        passed,
        validityDays,
        notes: notes.trim() ? notes.trim() : null,
        inspectedAtUtc: inspectedAt ? new Date(`${inspectedAt}T12:00:00Z`).toISOString() : null
      });
      setCreated(row);
      setStep('done');
      onRecorded?.();
    } catch (caught) {
      setError(caught);
    } finally {
      setBusy(false);
    }
  };

  const steps = useMemo(
    () => [
      { id: 1, label: t('wiz.stepDevice') },
      { id: 2, label: t('wiz.stepResult') },
      { id: 3, label: t('wiz.stepConfirm') }
    ],
    [t]
  );

  const activeIndex = step === 'done' ? 3 : step;

  return (
    <Modal open={open} title={t('wiz.title')} onClose={onClose}>
      <div className="wiz">
        {step !== 'done' ? (
          <ol className="wiz-steps">
            {steps.map((item) => (
              <li
                key={item.id}
                className={`wiz-step ${item.id === activeIndex ? 'is-active' : ''} ${item.id < activeIndex ? 'is-done' : ''}`}
              >
                <span className="wiz-num">{item.id < activeIndex ? '✓' : item.id}</span>
                <span>{item.label}</span>
              </li>
            ))}
          </ol>
        ) : null}

        {error ? <ErrorNote error={error} /> : null}

        {step === 1 ? (
          <div className="wiz-body">
            <label className="field">
              <span className="field-label">{t('wiz.findDevice')}</span>
              <input
                className="input"
                autoFocus
                value={query}
                placeholder={t('wiz.findDeviceHint')}
                onChange={(event) => setQuery(event.target.value)}
              />
            </label>

            {results === null ? (
              <p className="tiny muted">{t('common.loading')}</p>
            ) : results.length === 0 ? (
              <p className="empty-hint">{t('wiz.noDevice')}</p>
            ) : (
              <ul className="wiz-results">
                {results.map((row) => (
                  <li key={row.id}>
                    <button type="button" className="wiz-device" onClick={() => choose(row)}>
                      <span className="wiz-device-main">
                        <b>{row.label}</b>
                        <span className="tiny muted">
                          {row.serialNumber || row.partNumber} · {pick(row.departmentNameAr, row.departmentNameEn)}
                        </span>
                      </span>
                      <span className={`tag ${row.isOutOfService ? 'tag-off' : 'tag-ok'}`}>
                        {pick(row.stateAr, row.stateEn)}
                      </span>
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </div>
        ) : null}

        {step === 2 && device ? (
          <div className="wiz-body">
            <div className="wiz-picked">
              <b>{device.label}</b>
              <span className="tiny muted">
                {device.serialNumber || device.partNumber} · {pick(device.departmentNameAr, device.departmentNameEn)}
              </span>
            </div>

            <div className="field">
              <span className="field-label">{t('wiz.result')}</span>
              <div className="wiz-choices">
                <button
                  type="button"
                  className={`wiz-choice ${passed ? 'is-on' : ''}`}
                  onClick={() => setPassed(true)}
                >
                  <b>{t('wiz.pass')}</b>
                  <span>{t('wiz.passHint')}</span>
                </button>
                <button
                  type="button"
                  className={`wiz-choice ${!passed ? 'is-on is-fail' : ''}`}
                  onClick={() => setPassed(false)}
                >
                  <b>{t('wiz.fail')}</b>
                  <span>{t('wiz.failHint')}</span>
                </button>
              </div>
            </div>

            <div className="wiz-row">
              <DateField label={t('wiz.date')} value={inspectedAt} onChange={setInspectedAt} />
              <label className="field">
                <span className="field-label">{t('wiz.validity')}</span>
                <input
                  className="input"
                  type="number"
                  min={1}
                  max={3650}
                  value={validityDays}
                  onChange={(event) => setValidityDays(Number(event.target.value) || 1)}
                />
                <span className="field-hint">{t('wiz.validityHint')}</span>
              </label>
            </div>

            <label className="field">
              <span className="field-label">{t('wiz.notes')}</span>
              <textarea
                className="input"
                rows={2}
                value={notes}
                placeholder={t('wiz.notesHint')}
                onChange={(event) => setNotes(event.target.value)}
              />
            </label>

            <div className="wiz-actions">
              <button type="button" className="btn btn-ghost" onClick={() => setStep(1)}>
                {t('wiz.back')}
              </button>
              <button type="button" className="btn btn-primary" onClick={() => setStep(3)}>
                {t('wiz.next')}
              </button>
            </div>
          </div>
        ) : null}

        {step === 3 && device ? (
          <div className="wiz-body">
            <dl className="wiz-summary">
              <div>
                <dt>{t('wiz.stepDevice')}</dt>
                <dd>{device.label}</dd>
              </div>
              <div>
                <dt>{t('wiz.result')}</dt>
                <dd>{passed ? t('wiz.pass') : t('wiz.fail')}</dd>
              </div>
              <div>
                <dt>{t('wiz.date')}</dt>
                <dd>{formatPlainDate(inspectedAt, lang)}</dd>
              </div>
              <div>
                <dt>{t('wiz.validity')}</dt>
                <dd>
                  {validityDays} {t('inspection.days')}
                </dd>
              </div>
            </dl>
            {notes.trim() ? <p className="wiz-note">{notes.trim()}</p> : null}
            <p className="tiny muted">{t('wiz.confirmHint')}</p>

            <div className="wiz-actions">
              <button type="button" className="btn btn-ghost" onClick={() => setStep(2)} disabled={busy}>
                {t('wiz.back')}
              </button>
              <button type="button" className="btn btn-primary" onClick={() => void save()} disabled={busy}>
                {busy ? t('common.saving') : t('wiz.save')}
              </button>
            </div>
          </div>
        ) : null}

        {step === 'done' && created ? (
          <div className="wiz-body wiz-done">
            <div className="wiz-check">✓</div>
            <h3>{t('wiz.doneTitle')}</h3>
            <p className="wiz-cert mono">{created.certificateNumber}</p>
            <p className="tiny muted">
              {created.equipmentLabel ?? device?.label} · {passed ? t('wiz.pass') : t('wiz.fail')} ·{' '}
              {created.validityDays} {t('inspection.days')}
            </p>
            <div className="wiz-actions">
              <button
                type="button"
                className="btn btn-ghost"
                onClick={async () => {
                  const blob = await api.getCertificatePdf(created.id);
                  downloadBlob(blob, `${created.certificateNumber}.pdf`);
                }}
              >
                {t('wiz.openCertificate')}
              </button>
              <button type="button" className="btn btn-primary" onClick={reset}>
                {t('wiz.another')}
              </button>
            </div>
          </div>
        ) : null}
      </div>
    </Modal>
  );
}
