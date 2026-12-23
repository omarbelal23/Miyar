import React, { useCallback, useEffect, useMemo, useState } from 'react';
import { api } from './client';
import type { CertificateTemplate, Department, DeviceType, Equipment, Inspection } from './types';
import { useLanguage } from './i18n';
import { downloadBlob, formatPlainDate } from './format';
import DateField from './DateField';
import { ErrorNote, Modal } from './ui';

type Step = 1 | 2 | 3 | 'done';

/**
 * One measurement point as the technician types it; the error is computed by the server.
 * `percent` records that the limit came from the device's acceptance percentage, so the
 * certificate can print "1% FS = 0.01 MPa" instead of a bare number nobody chose.
 */
type Reading = {
  point: string;
  reference: string;
  measured: string;
  measured2: string;
  standardReading: string;
  standardReading2: string;
  tolerance: string;
  percent: number | null;
};

/** Full scale of a device range written "0 : 40 MPa". */
function fullScale(range: string): number | null {
  const match = /(-?\d+(?:\.\d+)?)\s*[:\-]\s*(-?\d+(?:\.\d+)?)/.exec(range ?? '');
  if (!match) return null;
  const span = Number(match[2]) - Number(match[1]);
  return Number.isFinite(span) && span > 0 ? span : null;
}

const normalizeType = (value: string) => value.trim().replace(/\s+/g, ' ').toLowerCase();

/** A 24-hour clock, typed with or without the colon: "2116" becomes "21:16". */
const CLOCK = /^([01]\d|2[0-3]):[0-5]\d$/;
const normalizeClock = (value: string) => {
  const digits = value.replace(/[^\d]/g, '').slice(0, 4);
  if (value.includes(':') || digits.length <= 2) {
    const [hour, minute] = value.split(':');
    const h = (hour ?? '').replace(/[^\d]/g, '').slice(0, 2);
    const m = (minute ?? '').replace(/[^\d]/g, '').slice(0, 2);
    return minute === undefined ? h : `${h}:${m}`;
  }
  return `${digits.slice(0, 2)}:${digits.slice(2)}`;
};

/** The limit the device's acceptance percentage produces, or '' when nobody has set one. */
function limitFromPercent(range: string, percent: number | null | undefined): string {
  const span = fullScale(range);
  if (!percent || !span) return '';
  const value = (percent / 100) * span;
  return String(Math.round(value * 100000) / 100000);
}

/**
 * The points come from the device's own range, so a technician confirms them instead of inventing
 * them: 0 / 25 / 50 / 75 / 100 % of the range the register already holds.
 */
function defaultPoints(range: string, unit: string, tolerance = '', percent: number | null = null): Reading[] {
  const match = /(-?\d+(?:\.\d+)?)\s*[:\-]\s*(-?\d+(?:\.\d+)?)/.exec(range ?? '');
  if (!match) return [];

  const from = Number(match[1]);
  const to = Number(match[2]);
  const shown = unit || (range.match(/[A-Za-z%]+\s*$/)?.[0] ?? '').trim();

  return [0, 0.25, 0.5, 0.75, 1].map((fraction) => {
    const value = from + (to - from) * fraction;
    const rounded = Math.round(value * 1000) / 1000;
    return {
      // No brackets around the Latin value: a Latin run inside an Arabic parenthetical comes out
      // with the bracket on the wrong end of the number. The figure sits after a dash instead.
      // The value first, then its share of the range: the column is narrow, and a label that gets
      // clipped loses its unit, which on a pressure device reads as a hundredfold error.
      point: `${rounded}${shown ? ' ' + shown : ''} · ${Math.round(fraction * 100)}%`,
      reference: '',
      measured: '',
      measured2: '',
      standardReading: '',
      standardReading2: '',
      tolerance,
      percent
    };
  });
}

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
  // No default. A result nobody chose is a result nobody is accountable for, and the paper it
  // prints is a claim about a measurement.
  const [passed, setPassed] = useState<boolean | null>(null);
  const [validityDays, setValidityDays] = useState(365);
  const [inspectedAt, setInspectedAt] = useState(() => new Date().toISOString().slice(0, 10));
  // The calibration happened at a time, not at noon. This used to be hard-coded to 12:00Z, which
  // stamped every job seven hours away from the moment it was recorded.
  const [inspectedTime, setInspectedTime] = useState(() => {
    const now = new Date();
    return `${String(now.getHours()).padStart(2, '0')}:${String(now.getMinutes()).padStart(2, '0')}`;
  });
  const [notes, setNotes] = useState('');
  const [readings, setReadings] = useState<Reading[]>([]);
  const [standard, setStandard] = useState('');
  const [standardCert, setStandardCert] = useState('');
  const [standardDue, setStandardDue] = useState('');
  const [procedure, setProcedure] = useState('');
  const [temperature, setTemperature] = useState('');
  const [humidity, setHumidity] = useState('');
  const [uncertainty, setUncertainty] = useState('');
  const [coverage, setCoverage] = useState('2');
  const [approver, setApprover] = useState('');
  const [showCertificateData, setShowCertificateData] = useState(false);
  const [overrideReason, setOverrideReason] = useState('');
  const [labStandard, setLabStandard] = useState<Department | null>(null);
  const [deviceTypes, setDeviceTypes] = useState<DeviceType[]>([]);
  const [templates, setTemplates] = useState<CertificateTemplate[]>([]);
  const [templateCode, setTemplateCode] = useState<string>('');
  const [temperatureStart, setTemperatureStart] = useState('');
  const [temperatureEnd, setTemperatureEnd] = useState('');
  const [zeroM1, setZeroM1] = useState('');
  const [zeroM2, setZeroM2] = useState('');
  const [zeroThird, setZeroThird] = useState('');
  const [referenceZero, setReferenceZero] = useState('');
  const [previousCert, setPreviousCert] = useState('');
  const [previousDate, setPreviousDate] = useState('');
  const [signatureNames, setSignatureNames] = useState<Record<number, string>>({});
  const [typedLimit, setTypedLimit] = useState(false);
  const [limitSource, setLimitSource] = useState<
    { kind: 'device' | 'type'; percent: number; label?: string } | null
  >(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [created, setCreated] = useState<Inspection | null>(null);

  const reset = useCallback(() => {
    setStep(initialEquipment ? 2 : 1);
    setQuery('');
    setResults(null);
    setDevice(initialEquipment ?? null);
    setPassed(null);
    setValidityDays(initialEquipment?.calibrationIntervalDays || 365);
    setInspectedAt(new Date().toISOString().slice(0, 10));
    setNotes('');
    setError(null);
    setCreated(null);
    setBusy(false);
    // Nothing from the last job survives into the next one: reopening the wizard used to show the
    // previous job's readings and limit on top of the device that had just been calibrated.
    setReadings([]);
    setTemplateCode('');
    setLimitSource(null);
    setTypedLimit(false);
    setStandard('');
    setStandardCert('');
    setStandardDue('');
    setProcedure('');
    setTemperature('');
    setHumidity('');
    setTemperatureStart('');
    setTemperatureEnd('');
    setZeroM1('');
    setZeroM2('');
    setZeroThird('');
    setReferenceZero('');
    setPreviousCert('');
    setPreviousDate('');
    setSignatureNames({});
    setOverrideReason('');
    setApprover('');
  }, [initialEquipment]);

  useEffect(() => {
    if (!open) reset();
  }, [open, reset]);

  /**
   * Opened on a device from its own page: the wizard starts at step 2, so the same preparation the
   * picker does has to run here. Without this the points arrived blank and the acceptance figure
   * never reached the rows, which is exactly what the lab saw.
   */
  useEffect(() => {
    if (!open || !initialEquipment || deviceTypes.length === 0) return;
    if (readings.length > 0) return;
    applyDevice(initialEquipment);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [open, initialEquipment, deviceTypes]);

  useEffect(() => {
    if (!open) return;
    api
      .listDeviceTypes()
      .then(setDeviceTypes)
      .catch(() => setDeviceTypes([]));
    api
      .listCertificateTemplates()
      .then(setTemplates)
      .catch(() => setTemplates([]));
  }, [open]);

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
    applyDevice(row);
  };

  /**
   * Everything the wizard knows about a device before the technician types anything: the interval,
   * the points from its range, and where its acceptance figure comes from. This runs both when the
   * device is picked in step 1 and when the wizard is opened on a device from its own page - the
   * second path used to skip it entirely, which is why the type percentage never arrived there.
   */
  const applyDevice = (row: Equipment) => {
    setDevice(row);
    setValidityDays(row.calibrationIntervalDays || 365);

    // Where the figure comes from, in the order the lab decides it: the device's own override,
    // then the percentage its type carries. Neither is a guess, and neither is invented here.
    const typeRow = deviceTypes.find((type) => normalizeType(type.name) === normalizeType(row.deviceType ?? ''));
    const percent = row.acceptancePercentFs ?? typeRow?.acceptancePercentFs ?? null;
    setLimitSource(
      row.acceptancePercentFs != null
        ? { kind: 'device', percent: row.acceptancePercentFs }
        : typeRow?.acceptancePercentFs != null
          ? { kind: 'type', percent: typeRow.acceptancePercentFs, label: typeRow.displayName }
          : null
    );

    // When nobody has recorded a figure the rows stay blank: the paper must not judge a guess.
    setTypedLimit(false);
    setReadings(defaultPoints(row.range, '', limitFromPercent(row.range, percent), percent));
    setStep(2);
    void loadLabStandard(row.departmentId);
  };

  /**
   * The lab records its reference standard once; every certificate the lab issues prints it. It is
   * copied onto the job here so the paper keeps the standard that was in force on the day, even
   * after the lab later changes it.
   */
  const loadLabStandard = async (departmentId: number) => {
    try {
      const department = await api.getDepartment(departmentId);
      setLabStandard(department);
      if (department.referenceStandardName) setStandard((current) => current || department.referenceStandardName || '');
      if (department.referenceStandardCertificate) {
        setStandardCert((current) => current || department.referenceStandardCertificate || '');
      }
      if (department.referenceStandardDueAtUtc) {
        setStandardDue((current) => current || department.referenceStandardDueAtUtc!.slice(0, 10));
      }
    } catch {
      // The certificate falls back to the lab's standard on the server either way.
    }
  };

  const save = async () => {
    if (!device) return;
    setBusy(true);
    setError(null);
    try {
      const row = await api.createInspection({
        equipmentId: device.id,
        passed: passed === true,
        validityDays,
        notes: notes.trim() ? notes.trim() : null,
        // Local wall-clock date and time as the lab reads them, converted once to the instant.
        inspectedAtUtc: inspectedAt ? new Date(`${inspectedAt}T${inspectedTime || '12:00'}:00`).toISOString() : null,
        referenceStandardName: standard.trim() || null,
        referenceStandardCertificate: standardCert.trim() || null,
        referenceStandardDueAtUtc: standardDue ? new Date(`${standardDue}T12:00:00Z`).toISOString() : null,
        procedureRef: procedure.trim() || null,
        temperatureC: temperature.trim() ? Number(temperature) : null,
        humidityPercent: humidity.trim() ? Number(humidity) : null,
        uncertaintyValue: uncertainty.trim() ? Number(uncertainty) : null,
        uncertaintyUnit: uncertainty.trim() ? device.range.match(/[A-Za-z%]+\s*$/)?.[0]?.trim() ?? null : null,
        coverageFactor: uncertainty.trim() ? Number(coverage || '2') : null,
        approvedByName: approver.trim() || null,
        overrideReason: overrideReason.trim() || null,
        certificateTemplateCode: templateCode || null,
        temperatureStartC: temperatureStart.trim() ? Number(temperatureStart) : null,
        temperatureEndC: temperatureEnd.trim() ? Number(temperatureEnd) : null,
        zeroBeforeM1: zeroM1.trim() ? Number(zeroM1) : null,
        zeroBeforeM2: zeroM2.trim() ? Number(zeroM2) : null,
        zeroAfterThirdRun: zeroThird.trim() ? Number(zeroThird) : null,
        referenceZeroDeviation: referenceZero.trim() ? Number(referenceZero) : null,
        previousCertificateNumber: previousCert.trim() || null,
        previousCertificateDateUtc: previousDate ? new Date(`${previousDate}T12:00:00Z`).toISOString() : null,
        signatures: (templates.find((t) => t.code === templateCode)?.signatures ?? []).map((slot: { slot: number; role: string; position?: string | null }) => ({
          slot: slot.slot,
          role: slot.role,
          position: slot.position ?? null,
          name: (signatureNames[slot.slot] ?? '').trim() || null
        })),
        readings: readings
          .filter((row) => row.measured.trim() !== '' || row.standardReading.trim() !== '')
          .map((row) => ({
            point: row.point,
            // One figure per point, typed once. His paper has a single standard reading per point,
            // and two boxes that ask for the same number are a trap on every point of every
            // accredited certificate. The typed figure is the standard's reading and the nominal
            // it is compared with.
            referenceValue: row.standardReading.trim() === '' ? null : Number(row.standardReading),
            measuredValue: row.measured.trim() === '' ? null : Number(row.measured),
            measuredValue2: row.measured2.trim() === '' ? null : Number(row.measured2),
            standardValue: row.standardReading.trim() === '' ? null : Number(row.standardReading),
            standardValue2: row.standardReading2.trim() === '' ? null : Number(row.standardReading2),
            tolerance: row.tolerance.trim() === '' ? null : Number(row.tolerance),
            acceptancePercent: row.percent,
            unit: null
          }))
      });
      setCreated(row);
      // One button, and the certificate comes down: no preview screen to confirm, and the dates
      // are the moment's own.
      try {
        downloadBlob(await api.inspectionFormPdf(row.id), `${row.certificateNumber}.pdf`);
      } catch {
        // The certificate is issued either way; it downloads again from its row in السجلات.
      }
      setStep('done');
      onRecorded?.();
    } catch (caught) {
      setError(caught);
    } finally {
      setBusy(false);
    }
  };

  /**
   * Each point judges itself as the technician types: the certificate must never print a row that
   * says غير مطابق under a green "ناجح". A pass over an outside point needs a recorded reason.
   */
  const rowVerdict = (row: Reading): 'pass' | 'fail' | null => {
    const measured = Number(row.measured);
    const reference = Number(row.standardReading);
    const limit = Number(row.tolerance);

    if (row.measured.trim() === '' || row.standardReading.trim() === '' || row.tolerance.trim() === '') return null;
    if (Number.isNaN(measured) || Number.isNaN(reference) || Number.isNaN(limit)) return null;

    return Math.abs(measured - reference) <= Math.abs(limit) ? 'pass' : 'fail';
  };

  // A point with no limit cannot be judged, and a certificate must never print a verdict it
  // cannot support. The device's acceptance percentage is what fills these in.
  const missingLimit = readings.some((row) => row.tolerance.trim() === '');
  // A reading row counts only when the nominal and the measured value are both there: an empty
  // table issues nothing, however confidently the result is chosen.
  const filledRows = readings.filter((row) => row.standardReading.trim() !== '' && row.measured.trim() !== '').length;
  const noReadings = filledRows === 0;
  const incompleteRows = readings.some((row) => (row.standardReading.trim() === '') !== (row.measured.trim() === ''));
  const resultChosen = passed !== null;
  const blockReason = !templateCode
    ? t('wiz.blockNoForm')
    : !resultChosen
      ? t('wiz.blockNoResult')
    : noReadings
      ? t('wiz.blockNoReadings')
      : incompleteRows
        ? t('wiz.blockIncomplete')
        : missingLimit
          ? t('wiz.blockNoLimit')
          : null;
  const outsideCount = readings.filter((row) => rowVerdict(row) === 'fail').length;
  // A row with no limit cannot be judged, so a pass cannot be chosen while one is blank: the
  // certificate would assert a result against a criterion the job never had.
  const canPass = filledRows > 0 && !missingLimit && (outsideCount === 0 || overrideReason.trim().length >= 4);
  // A result the readings do not support never looks chosen: the pass card is refused, the failure
  // card carries the screen, and the reason field is visibly the thing that unlocks the pass.
  const effectivePass = passed === true && canPass;

  const template = templates.find((item) => item.code === templateCode) ?? null;
  const twoRuns = template?.requiresTwoRuns ?? false;
  // The limit is a number in the device's own unit, so the cell says which unit that is.
  const limitUnit = (device?.range ?? '').match(/[A-Za-z%]+\s*$/)?.[0]?.trim() ?? '';
  const needsDrift = template?.requiresDrift ?? false;
  const needsBudget = template?.requiresUncertaintyBudget ?? false;
  const needsPair = (template?.environmentMode ?? 0) === 2;
  // His accredited results sheet prints two reference readings per point, so the form asks for both
  // on that sheet only; the other sheets print one and would show an empty column.
  const twoReference = templateCode === 'F/AD.P/11/03';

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
    <Modal open={open} title={t('wiz.title')} onClose={onClose} wide>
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

        {step !== 'done' ? (
          <p className="wiz-intro">
            {t(step === 1 ? 'wiz.intro1' : step === 2 ? 'wiz.intro2' : 'wiz.intro3')}
          </p>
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
                placeholder="" 
                onChange={(event) => setQuery(event.target.value)}
              />
              <span className="field-hint">{t('wiz.hint.device')}</span>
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

            <label className="field">
              <span className="field-label">{t('wiz.formRequired')}</span>
              <select className="input" value={templateCode} onChange={(event) => setTemplateCode(event.target.value)}>
                <option value="">{t('wiz.formPick')}</option>
                {templates.map((item) => (
                  <option key={item.code} value={item.code}>
                    {item.name} · {item.code}
                  </option>
                ))}
              </select>
              <span className="field-hint">{t('wiz.hint.form')}</span>
            </label>

            <div className="field">
              <span className="field-label">{t('wiz.result')}</span>
              <div className="wiz-choices">
                <button
                  type="button"
                  className={`wiz-choice ${effectivePass ? 'is-on' : ''} ${!canPass ? 'is-refused' : ''}`}
                  onClick={() => canPass && setPassed(true)}
                  disabled={!canPass}
                  title={canPass ? undefined : filledRows === 0 ? t('wiz.passNeedReadings') : t('wiz.passBlocked')}
                >
                  <b>{t('wiz.pass')}</b>
                  <span>{canPass ? t('wiz.passHint') : filledRows === 0 ? t('wiz.passNeedReadings') : t('wiz.passRefused')}</span>
                </button>
                <button
                  type="button"
                  className={`wiz-choice ${!effectivePass ? 'is-on is-fail' : ''}`}
                  onClick={() => setPassed(false)}
                >
                  <b>{t('wiz.fail')}</b>
                  <span>{t('wiz.failHint')}</span>
                </button>
              </div>
              <span className="field-hint">{t('wiz.hint.result')}</span>
            </div>

            <div className="field">
              <span className="field-label">{t('wiz.points')}</span>
              <span className="field-hint">{t('wiz.hint.columns')}</span>
              {twoReference ? <span className="field-hint">{t('wiz.hint.twoReadings')}</span> : null}
              <div className="readings">
                <div className={`readings-head ${twoRuns ? 'is-two-runs' : ''} ${twoReference ? 'is-two-reference' : ''}`}>
                  <span>
                    {t('wiz.point')}
                    <i className="readings-sub">{t('wiz.hint.point')}</i>
                  </span>
                  <span>
                    {t('wiz.standardReading')}
                    <i className="readings-sub">{t('wiz.hint.standardReading')}</i>
                  </span>
                  {twoReference ? (
                    <span>
                      {t('wiz.standardReading2')}
                      <i className="readings-sub">{t('wiz.hint.standardReading2')}</i>
                    </span>
                  ) : null}
                  <span>
                    {t('wiz.measured')}
                    <i className="readings-sub">{t('wiz.hint.measured')}</i>
                  </span>
                  {twoRuns ? (
                    <span>
                      {t('wiz.measured2')}
                      <i className="readings-sub">{t('wiz.hint.measured2')}</i>
                    </span>
                  ) : null}
                  <span>
                    {t('wiz.limit')}
                    <i className="readings-sub">
                      {typedLimit
                        ? t('wiz.limitHeadTyped')
                        : limitSource
                          ? limitSource.kind === 'type'
                            ? t('wiz.limitHeadType', { p: limitSource.percent })
                            : t('wiz.limitHeadDevice', { p: limitSource.percent })
                          : t('wiz.limitHeadNone')}
                    </i>
                  </span>
                  <span>
                    {t('wiz.verdict')}
                    <i className="readings-sub">{t('wiz.hint.verdict')}</i>
                  </span>
                </div>
                {readings.map((row, index) => (
                  <div className={`readings-row ${twoRuns ? 'is-two-runs' : ''} ${twoReference ? 'is-two-reference' : ''}`} key={index}>
                    <input
                      className="input"
                      placeholder={t('wiz.point')}
                      value={row.point}
                      onChange={(event) =>
                        setReadings((current) =>
                          current.map((item, i) => (i === index ? { ...item, point: event.target.value } : item))
                        )
                      }
                    />
                    <input
                      className="input mono"
                      dir="ltr"
                      inputMode="decimal"
                      placeholder="M1"
                      value={row.standardReading}
                      onChange={(event) =>
                        setReadings((current) =>
                          current.map((item, i) => (i === index ? { ...item, standardReading: event.target.value } : item))
                        )
                      }
                    />
                    {twoReference ? (
                      <input
                        className="input mono"
                        dir="ltr"
                        inputMode="decimal"
                        placeholder="M2"
                        value={row.standardReading2}
                        onChange={(event) =>
                          setReadings((current) =>
                            current.map((item, i) => (i === index ? { ...item, standardReading2: event.target.value } : item))
                          )
                        }
                      />
                    ) : null}
                    <input
                      className="input mono"
                      dir="ltr"
                      inputMode="decimal"
                      placeholder={t('wiz.measured')}
                      value={row.measured}
                      onChange={(event) =>
                        setReadings((current) =>
                          current.map((item, i) => (i === index ? { ...item, measured: event.target.value } : item))
                        )
                      }
                    />
                    {twoRuns ? (
                      <input
                        className="input mono"
                        dir="ltr"
                        inputMode="decimal"
                        placeholder={t('wiz.measured2')}
                        value={row.measured2}
                        onChange={(event) =>
                          setReadings((current) =>
                            current.map((item, i) => (i === index ? { ...item, measured2: event.target.value } : item))
                          )
                        }
                      />
                    ) : null}
                    <div className="limit-cell">
                    <input
                      className="input mono"
                      dir="ltr"
                      inputMode="decimal"
                      value={row.tolerance}
                      placeholder="— (يُستكمل)"
                      onChange={(event) => {
                        setTypedLimit(true);
                        setReadings((current) =>
                          // A typed limit is the technician's own figure for this job, so the
                          // certificate prints that number and not a percentage it did not use.
                          current.map((item, i) =>
                            i === index ? { ...item, tolerance: event.target.value, percent: null } : item
                          )
                        );
                      }}
                    />
                    {limitUnit ? <span className="limit-unit">{limitUnit}</span> : null}
                    </div>
                    <span
                      className={`pill ${rowVerdict(row) === 'fail' ? 'pill-fail' : rowVerdict(row) === 'pass' ? 'pill-on' : ''}`}
                    >
                      {rowVerdict(row) === null ? '—' : rowVerdict(row) === 'pass' ? t('wiz.pointPass') : t('wiz.pointFail')}
                    </span>
                  </div>
                ))}
              </div>
              {outsideCount > 0 ? (
                <label className="field">
                  <span className="field-label">{t('wiz.overrideReason')}</span>
                  <input
                    className={`input ${!canPass ? 'input-unlock' : ''}`}
                    value={overrideReason}
                    placeholder={t('wiz.overrideHint')}
                    onChange={(event) => {
                      setOverrideReason(event.target.value);
                      if (event.target.value.trim().length < 4) setPassed(false);
                    }}
                  />
                  <span className="field-hint">{t('wiz.overrideWhy', { n: outsideCount })}</span>
                </label>
              ) : null}
              {missingLimit && !typedLimit ? <p className="tiny muted">{t('wiz.limitNowhere')}</p> : null}
              <div className="readings-actions">
                <button
                  type="button"
                  className="btn btn-ghost btn-sm"
                  onClick={() =>
                    setReadings((current) => [
                      ...current,
                      { point: '', reference: '', measured: '', measured2: '', standardReading: '', standardReading2: '', tolerance: '', percent: null }
                    ])
                  }
                >
                  {t('wiz.addPoint')}
                </button>
                {readings.length > 1 ? (
                  <button
                    type="button"
                    className="btn btn-ghost btn-sm"
                    onClick={() => setReadings((current) => current.slice(0, -1))}
                  >
                    {t('wiz.removePoint')}
                  </button>
                ) : null}
              </div>
            </div>

            <div className="wiz-row">
              <div className="field">
                <DateField label={t('wiz.date')} value={inspectedAt} onChange={setInspectedAt} />
                <span className="field-hint">{t('wiz.hint.date')}</span>
              </div>
              <label className="field">
                <span className="field-label">{t('wiz.time')}</span>
                <input
                  className="input mono"
                  dir="ltr"
                  inputMode="numeric"
                  placeholder="21:16"
                  maxLength={5}
                  value={inspectedTime}
                  onChange={(event) => setInspectedTime(normalizeClock(event.target.value))}
                  onBlur={() => setInspectedTime((current) => (CLOCK.test(current) ? current : '12:00'))}
                />
                <span className="field-hint">{t('wiz.hint.time')}</span>
              </label>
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
                placeholder="" 
                onChange={(event) => setNotes(event.target.value)}
              />
              <span className="field-hint">{t('wiz.hint.notes')}</span>
            </label>

            <div className="wiz-actions">
              <button type="button" className="btn btn-ghost" onClick={() => setStep(1)}>
                {t('wiz.back')}
              </button>
              <button type="button" className="btn btn-primary" onClick={() => setStep(3)} disabled={blockReason !== null}>
                {t('wiz.next')}
              </button>
              {blockReason ? <span className="field-hint is-blocked">{blockReason}</span> : null}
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
                <dt>{t('wiz.formRow')}</dt>
                <dd>{template ? `${template.name} · ${template.code}` : '—'}</dd>
              </div>
              <div>
                <dt>{t('wiz.result')}</dt>
                <dd>{passed === true ? t('wiz.pass') : passed === false ? t('wiz.fail') : t('wiz.noResult')}</dd>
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

            <button
              type="button"
              className="btn btn-ghost btn-sm"
              onClick={() => setShowCertificateData((value) => !value)}
            >
              {showCertificateData ? t('wiz.hideCertData') : t('wiz.certData')}
            </button>

            {showCertificateData ? (
              <div className="form-grid">
                <label className="field">
                  <span className="field-label">{t('wiz.standard')}</span>
                  <input className="input" value={standard} onChange={(e) => setStandard(e.target.value)} />
                  {labStandard?.referenceStandardName ? (
                    <span className="field-hint">{t('wiz.standardFromLab', { name: labStandard.referenceStandardName })}</span>
                  ) : (
                    <span className="field-hint">{t('wiz.hint.standard')}</span>
                  )}
                </label>
                <label className="field">
                  <span className="field-label">{t('wiz.standardCert')}</span>
                  <input className="input mono" dir="ltr" value={standardCert} onChange={(e) => setStandardCert(e.target.value)} />
                  <span className="field-hint">{t('wiz.hint.standardCert')}</span>
                </label>
                <div className="field">
                  <DateField label={t('wiz.standardDue')} value={standardDue} onChange={setStandardDue} />
                  <span className="field-hint">{t('wiz.hint.standardDue')}</span>
                </div>
                <label className="field">
                  <span className="field-label">{t('wiz.procedure')}</span>
                  <input className="input" value={procedure} onChange={(e) => setProcedure(e.target.value)} />
                  <span className="field-hint">{t('wiz.hint.procedure')}</span>
                </label>
                <label className="field">
                  <span className="field-label">{t('wiz.temperature')}</span>
                  <input className="input mono" dir="ltr" inputMode="decimal" value={temperature} onChange={(e) => setTemperature(e.target.value)} />
                  <span className="field-hint">{t('wiz.hint.temperature')}</span>
                </label>
                <label className="field">
                  <span className="field-label">{t('wiz.humidity')}</span>
                  <input className="input mono" dir="ltr" inputMode="decimal" value={humidity} onChange={(e) => setHumidity(e.target.value)} />
                  <span className="field-hint">{t('wiz.hint.humidity')}</span>
                </label>
                <label className="field">
                  <span className="field-label">{t('wiz.uncertainty')}</span>
                  <input className="input mono" dir="ltr" inputMode="decimal" value={uncertainty} onChange={(e) => setUncertainty(e.target.value)} />
                  <span className="field-hint">{t('wiz.hint.uncertainty')}</span>
                </label>
                <label className="field">
                  <span className="field-label">{t('wiz.coverage')}</span>
                  <input className="input mono" dir="ltr" inputMode="decimal" value={coverage} onChange={(e) => setCoverage(e.target.value)} />
                  <span className="field-hint">{t('wiz.hint.coverage')}</span>
                </label>
                {needsPair ? (
                  <>
                    <label className="field">
                      <span className="field-label">{t('wiz.tempStart')}</span>
                      <input className="input mono" dir="ltr" inputMode="decimal" value={temperatureStart} onChange={(e) => setTemperatureStart(e.target.value)} />
                      <span className="field-hint">{t('wiz.hint.tempPair')}</span>
                    </label>
                    <label className="field">
                      <span className="field-label">{t('wiz.tempEnd')}</span>
                      <input className="input mono" dir="ltr" inputMode="decimal" value={temperatureEnd} onChange={(e) => setTemperatureEnd(e.target.value)} />
                    </label>
                  </>
                ) : null}

                {needsBudget ? (
                  <>
                    <label className="field">
                      <span className="field-label">{t('wiz.zeroM1')}</span>
                      <input className="input mono" dir="ltr" inputMode="decimal" value={zeroM1} onChange={(e) => setZeroM1(e.target.value)} />
                      <span className="field-hint">{t('wiz.hint.zeroM1')}</span>
                    </label>
                    <label className="field">
                      <span className="field-label">{t('wiz.zeroM2')}</span>
                      <input className="input mono" dir="ltr" inputMode="decimal" value={zeroM2} onChange={(e) => setZeroM2(e.target.value)} />
                      <span className="field-hint">{t('wiz.hint.zeroM2')}</span>
                    </label>
                    <label className="field">
                      <span className="field-label">{t('wiz.zeroThird')}</span>
                      <input className="input mono" dir="ltr" inputMode="decimal" value={zeroThird} onChange={(e) => setZeroThird(e.target.value)} />
                      <span className="field-hint">{t('wiz.hint.zeroThird')}</span>
                    </label>
                    <label className="field">
                      <span className="field-label">{t('wiz.referenceZero')}</span>
                      <input className="input mono" dir="ltr" inputMode="decimal" value={referenceZero} onChange={(e) => setReferenceZero(e.target.value)} />
                      <span className="field-hint">{t('wiz.hint.referenceZero')}</span>
                    </label>
                  </>
                ) : null}

                {needsDrift ? (
                  <>
                    <label className="field">
                      <span className="field-label">{t('wiz.previousCert')}</span>
                      <input className="input mono" dir="ltr" value={previousCert} onChange={(e) => setPreviousCert(e.target.value)} />
                      <span className="field-hint">{t('wiz.hint.drift')}</span>
                    </label>
                    <DateField label={t('wiz.previousDate')} value={previousDate} onChange={setPreviousDate} />
                  </>
                ) : null}

                {(template?.signatures ?? []).map((slot) => (
                  <label className="field" key={slot.slot}>
                    <span className="field-label">
                      {slot.role}
                      {slot.position ? ` · ${slot.position}` : ''}
                    </span>
                    <input
                      className="input"
                      value={signatureNames[slot.slot] ?? ''}
                      onChange={(e) => setSignatureNames((current) => ({ ...current, [slot.slot]: e.target.value }))}
                    />
                    <span className="field-hint">{t('wiz.hint.signature')}</span>
                  </label>
                ))}

              </div>
            ) : null}

            {missingLimit ? <p className="wiz-blocker">{t('wiz.limitMissing')}</p> : null}

            <p className="tiny muted">{t('wiz.confirmHint')}</p>

            <div className="wiz-actions">
              <button type="button" className="btn btn-ghost" onClick={() => setStep(2)} disabled={busy}>
                {t('wiz.back')}
              </button>
              <button
                type="button"
                className="btn btn-primary"
                onClick={() => void save()}
                disabled={busy || blockReason !== null}
              >
                {busy ? t('common.saving') : t('wiz.save')}
              </button>
              {blockReason ? <span className="field-hint is-blocked">{blockReason}</span> : null}
            </div>
          </div>
        ) : null}

        {step === 'done' && created ? (
          <div className="wiz-body wiz-done">
            <div className="wiz-check">✓</div>
            <h3>{t('wiz.doneTitle')}</h3>
            <p className="wiz-cert mono">{created.certificateNumber}</p>
            <p className="tiny muted">
              {created.equipmentLabel ?? device?.label} · {created.passed ? t('wiz.pass') : t('wiz.fail')} ·{' '}
              {created.validityDays} {t('inspection.days')}
            </p>
            <div className="wiz-actions">
              <button
                type="button"
                className="btn btn-ghost"
                onClick={async () => {
                  const blob = await api.inspectionFormPdf(created.id);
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
