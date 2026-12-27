import React, { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { api } from './client';
import type { Equipment, QrPayload } from './types';
import { useAuth } from './auth';
import { useLanguage } from './i18n';
import { downloadBlob, formatDate, formatNumber } from './format';
import { Card, ErrorNote, Loading, Modal, Notice, StateChip } from './ui';
import Skeleton from './Skeleton';
import { DueText } from './Due';
import InspectionPanel from './InspectionPanel';
import CalibrationWizard from './CalibrationWizard';

export default function EquipmentDetail() {
  const { id } = useParams<{ id: string }>();
  const equipmentId = Number(id);
  const navigate = useNavigate();
  const { t, lang, pick } = useLanguage();
  const { isAdmin } = useAuth();

  const [device, setDevice] = useState<Equipment | null>(null);
  const [qr, setQr] = useState<QrPayload | null>(null);
  const [qrImage, setQrImage] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<unknown>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [uploading, setUploading] = useState(false);
  const [confirming, setConfirming] = useState(false);
  const [wizardOpen, setWizardOpen] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [copied, setCopied] = useState(false);

  const load = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [loaded, payload] = await Promise.all([api.getEquipment(equipmentId), api.getQr(equipmentId)]);
      setDevice(loaded);
      setQr(payload);
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, [equipmentId]);

  useEffect(() => {
    if (Number.isFinite(equipmentId)) void load();
  }, [equipmentId, load]);

  // The PNG needs the bearer token, so it is fetched as a blob and shown through an object URL.
  useEffect(() => {
    let url: string | null = null;
    let cancelled = false;

    api
      .getQrImage(equipmentId)
      .then((blob) => {
        if (cancelled) return;
        url = URL.createObjectURL(blob);
        setQrImage(url);
      })
      .catch(() => setQrImage(null));

    return () => {
      cancelled = true;
      if (url) URL.revokeObjectURL(url);
    };
  }, [equipmentId]);

  const upload = async (file: File | undefined) => {
    if (!file || !device) return;
    setUploading(true);
    setError(null);
    try {
      const updated = await api.uploadImage(device.id, file);
      setDevice(updated);
      setNotice(t('equip.imageUploaded'));
    } catch (caught) {
      setError(caught);
    } finally {
      setUploading(false);
    }
  };

  const remove = async () => {
    if (!device) return;
    setDeleting(true);
    try {
      await api.deleteEquipment(device.id);
      navigate('/equipment', { replace: true });
    } catch (caught) {
      setError(caught);
      setDeleting(false);
      setConfirming(false);
    }
  };

  const copyLink = async () => {
    if (!qr) return;
    try {
      await navigator.clipboard.writeText(qr.scanUrl);
      setCopied(true);
      window.setTimeout(() => setCopied(false), 2000);
    } catch {
      setCopied(false);
    }
  };

  if (loading) return <Skeleton kind="record" />;
  if (error && !device) return <ErrorNote error={error} onRetry={() => void load()} />;
  if (!device) return null;

  const printRecord = async () => {
    const blob = await api.getDeviceRecordPdf(equipmentId);
    downloadBlob(blob, `${device.deviceCode ?? device.label}-record.pdf`);
  };

  // The lab's three certificate forms, printed for the device he is standing on. Each prints its
  // own header, footer, form number and signature block; the device's data fills the cells the
  // register holds, and a device with no calibration yet prints the form blank to be written on.
  const certificateForms = [
    { key: 'accredited' as const, code: 'F/AD.P/11/03', label: 'cert.form.accredited' as const },
    { key: 'unaccredited' as const, code: 'F/AD.P/11/01', label: 'cert.form.unaccredited' as const },
    { key: 'internal' as const, code: 'N/523/4-A', label: 'cert.form.internal' as const }
  ];

  const printForm = async (form: 'accredited' | 'unaccredited' | 'internal') => {
    const blob = await api.deviceFormPdf(equipmentId, form);
    downloadBlob(blob, `${device.deviceCode ?? device.label}-${form}.pdf`);
  };

  // A value that is not in the register prints as a dash, never as a blank that reads like a zero.
  const dash = (value: string | number | null | undefined) =>
    value === null || value === undefined || String(value).trim() === '' ? '—' : String(value);

  // A unit is not a measurement. The register's accuracy cell, and its acceptance cell, hold the
  // bare unit with no figure behind it on every device, and printing that cell as it stands answers
  // a question nobody answered. The unit is kept beside a dash, so the cell says what is missing and
  // in what unit it will be filled. Same rule the printed forms and the certificates use: no digit,
  // no value.
  const quantity = (value: string | number | null | undefined) => {
    const text = value === null || value === undefined ? '' : String(value).trim();
    if (text === '') return { figure: '—', unit: null as string | null };
    return /\d/.test(text) ? { figure: text, unit: null as string | null } : { figure: '—', unit: text };
  };

  const quantityNode = (value: string | number | null | undefined) => {
    const { figure, unit } = quantity(value);
    return (
      <span className="quantity">
        <span className="mono" dir="ltr">
          {figure}
        </span>
        {unit ? (
          <span className="quantity-unit" dir="ltr" title={t('rec.unitOnly')}>
            {unit}
          </span>
        ) : null}
      </span>
    );
  };

  const record: Array<{ label: string; value: React.ReactNode }> = [
    { label: t('rec.deviceCode'), value: <span className="mono">{dash(device.deviceCode ?? device.label)}</span> },
    { label: t('rec.classification'), value: <span className="mono">{dash(device.classificationCode)}</span> },
    { label: t('rec.deviceType'), value: dash(device.deviceType) },
    { label: t('rec.activityCode'), value: <span className="mono">{dash(device.activityCode)}</span> },
    { label: t('rec.rankCode'), value: <span className="mono">{dash(device.rankCode)}</span> },
    { label: t('rec.centre'), value: <span className="mono">{dash(device.centreCode)}</span> },
    { label: t('rec.responsible'), value: dash(device.responsibleName) },
    { label: t('rec.responsibleNumber'), value: <span className="mono">{dash(device.responsibleRegisterNumber)}</span> },
    {
      label: t('rec.place1'),
      value: (
        <span className="stack-start">
          <span>{dash(device.calibrationLocation)}</span>
          <span className="tiny muted">
            {t('rec.week')} {dash(device.calibrationWeek)} · {t('rec.year')} {dash(device.calibrationYear)} ·{' '}
            {t('rec.lastDate')} {device.lastCalibrationDate ? formatDate(device.lastCalibrationDate, lang) : '—'}
          </span>
        </span>
      )
    },
    {
      label: t('rec.place2'),
      value: (
        <span className="stack-start">
          <span>{dash(device.calibrationLocation2)}</span>
          <span className="tiny muted">
            {t('rec.week')} {dash(device.calibrationWeek2)} · {t('rec.year')} {dash(device.calibrationYear2)} ·{' '}
            {t('rec.lastDate')} {device.lastCalibrationDate2 ? formatDate(device.lastCalibrationDate2, lang) : '—'}
          </span>
        </span>
      )
    },
    { label: t('rec.lastReport'), value: device.lastReportDate ? formatDate(device.lastReportDate, lang) : '—' },
    { label: t('rec.supplier'), value: dash(device.supplierName) },
    { label: t('rec.item'), value: dash(device.itemName) },
    { label: t('rec.model'), value: dash(device.modelType) },
    { label: t('equip.manufacture'), value: dash(device.manufacture) },
    { label: t('equip.resolution'), value: quantityNode(device.resolution) },
    { label: t('rec.serial'), value: <span className="mono">{dash(device.serialNumber)}</span> },
    { label: t('rec.purchase'), value: device.purchaseDate ? formatDate(device.purchaseDate, lang) : '—' },
    { label: t('rec.serviceStart'), value: device.serviceStartDate ? formatDate(device.serviceStartDate, lang) : '—' },
    {
      label: t('rec.repair'),
      value: (
        <span className="stack-start">
          <span className="mono">{dash(device.repairCode)}</span>
          <span className="tiny muted">{dash(device.repairState)}</span>
        </span>
      )
    },
    { label: t('rec.calibrator'), value: dash(device.calibratingEngineer) },
    {
      label: t('rec.acceptance'),
      value:
        device.acceptancePercentFs && device.acceptancePercentFs > 0 ? (
          <span className="mono">{`${formatNumber(device.acceptancePercentFs, lang)} % FS`}</span>
        ) : (
          quantityNode(device.acceptanceCriteria)
        )
    },
    { label: t('rec.workshop'), value: dash(device.workshop) },
    { label: t('rec.notes'), value: dash(device.notes) }
  ];

  const fields: Array<{ label: string; value: React.ReactNode }> = [
    { label: t('equip.partNumber'), value: <span className="mono">{device.partNumber}</span> },
    { label: t('equip.serialNumber'), value: <span className="mono">{device.serialNumber}</span> },
    { label: t('equip.range'), value: quantityNode(device.range) },
    { label: t('equip.accuracy'), value: quantityNode(device.accuracy) },
    { label: t('equip.department'), value: pick(device.departmentNameAr, device.departmentNameEn) },
    { label: t('equip.interval'), value: formatNumber(device.calibrationIntervalDays, lang) },
    { label: t('equip.lastCalibrated'), value: formatDate(device.lastCalibratedAtUtc, lang) },
    {
      label: t('equip.nextDue'),
      value: (
        <span className="stack-start">
          <span>{formatDate(device.nextDueAtUtc, lang)}</span>
          <DueText device={device} />
        </span>
      )
    }
  ];

  return (
    <>
      <div className="crumbs">
        <Link to="/equipment" className="link-quiet">
          {t('equip.title')}
        </Link>
        <span aria-hidden="true">/</span>
        <span>{device.label}</span>
      </div>

      <div className="detail-head">
        <div>
          <h1>{device.label}</h1>
          <p className="page-lead">
            <StateChip state={device.state} />
            {device.isOutOfService ? null : null}
          </p>
        </div>
        <div className="page-actions">
          <Link className="btn btn-ghost" to={`/equipment/${device.id}/edit`}>
            {t('action.edit')}
          </Link>
          {isAdmin ? (
            <button type="button" className="btn btn-danger" onClick={() => setConfirming(true)}>
              {t('action.delete')}
            </button>
          ) : null}
        </div>
      </div>

      {notice ? <Notice tone="success">{notice}</Notice> : null}
      {error ? <ErrorNote error={error} /> : null}

      <div className="detail-columns">
        <div className="detail-main">
          {/* The three certificate forms come first, above the device's own data: a person opens a
              device to print its certificate far more often than to read its record, and on a
              phone anything below the photo and the field list is a scroll away from being found. */}
          <Card title={t('equip.forms')}>
            <p className="tiny muted" style={{ marginBottom: 10 }}>{t('equip.formsLead')}</p>
            <div className="readings-actions">
              {certificateForms.map((form) => (
                <button
                  key={form.key}
                  type="button"
                  className="btn btn-ghost btn-sm"
                  onClick={() => void printForm(form.key)}
                >
                  <span>{t(form.label)}</span>
                  <span className="mono tiny muted" dir="ltr">{form.code}</span>
                </button>
              ))}
            </div>
          </Card>
          <Card title={t('equip.photo')}>
            {device.imagePath ? (
              <img
                className="device-photo"
                src={device.imagePath}
                alt={device.label}
                loading="lazy"
              />
            ) : (
              <div className="photo-placeholder">{t('equip.noPhoto')}</div>
            )}
            <div className="photo-actions">
              <label className="btn btn-ghost btn-file">
                {uploading ? t('common.loading') : t('action.upload')}
                <input
                  type="file"
                  accept="image/jpeg,image/png,image/webp"
                  hidden
                  disabled={uploading}
                  onChange={(event) => void upload(event.target.files?.[0])}
                />
              </label>
              <span className="tiny muted">{t('equip.imageHint')}</span>
            </div>
          </Card>

          {/* One record, not two. The page used to show بيانات الجهاز and البيانات الأساسية as
              separate cards with nothing saying why the fields were split, and a person reading it
              could not tell which card was which. This is the device's whole record in his own
              order: what it measures, where it is and who holds it, then the paperwork he keeps on
              it. Every field from both cards is here. */}
          <Card title={t('equip.recordFull')}>
            <p className="tiny muted" style={{ marginBottom: 10 }}>{t('equip.recordLead')}</p>
            <div className="readings-actions" style={{ marginBottom: 12 }}>
              <button type="button" className="btn btn-ghost btn-sm" onClick={() => void printRecord()}>
                {t('equip.printRecord')}
              </button>
            </div>

            <h3 className="record-section">{t('equip.recordMeasure')}</h3>
            <dl className="field-grid">
              {fields.map((field) => (
                <div className="field-row" key={field.label}>
                  <dt>{field.label}</dt>
                  <dd>{field.value}</dd>
                </div>
              ))}
            </dl>

            <h3 className="record-section">{t('equip.recordPaper')}</h3>
            <dl className="field-grid">
              {record
                .filter((field) => field.label !== t('rec.serial'))
                .map((field) => (
                  <div className="field-row" key={field.label}>
                    <dt>{field.label}</dt>
                    <dd>{field.value}</dd>
                  </div>
                ))}
            </dl>
          </Card>

          <InspectionPanel
            equipmentId={equipmentId}
            notice={notice}
            onRecord={() => setWizardOpen(true)}
          />

          <CalibrationWizard
            open={wizardOpen}
            onClose={() => setWizardOpen(false)}
            initialEquipment={device}
            onRecorded={() => void load()}
          />
        </div>

        <aside className="detail-side">
          <Card title={t('equip.qr')}>
            <div className="qr-box">
              {qrImage ? (
                <img src={qrImage} alt={t('equip.qr')} className="qr-image" />
              ) : (
                <div className="qr-placeholder">{t('common.loading')}</div>
              )}
            </div>
            <p className="tiny muted">{t('equip.qrHint')}</p>
            {/* The certificate's own public page, so scanning the device in front of a customer
                reaches the sheet without anyone holding the paper. */}
            {device?.currentCertificateVerifyUrl ? (
              <div className="qr-verify">
                <a
                  className="btn btn-ghost btn-sm"
                  href={device?.currentCertificateVerifyUrl}
                  target="_blank"
                  rel="noreferrer"
                >
                  {t('equip.verifyCertificate')}
                </a>
                <span className="tiny muted mono">{device?.currentCertificateNumber}</span>
              </div>
            ) : (
              <p className="tiny muted">{t('equip.noCertificate')}</p>
            )}
            {qr ? (
              <>
                <div className="qr-link mono" dir="ltr">
                  {qr.scanUrl}
                </div>
                <div className="qr-actions">
                  <a className="btn btn-primary btn-sm" href={qr.scanUrl} target="_blank" rel="noreferrer">
                    {t('action.open')}
                  </a>
                  <button type="button" className="btn btn-ghost btn-sm" onClick={() => void copyLink()}>
                    {copied ? t('action.copied') : t('action.copy')}
                  </button>
                </div>
              </>
            ) : null}
          </Card>
        </aside>
      </div>

      <Modal
        open={confirming}
        title={t('action.delete')}
        onClose={() => setConfirming(false)}
        footer={
          <>
            <button type="button" className="btn btn-ghost" onClick={() => setConfirming(false)}>
              {t('action.cancel')}
            </button>
            <button type="button" className="btn btn-danger" onClick={() => void remove()} disabled={deleting}>
              {deleting ? t('common.saving') : t('action.delete')}
            </button>
          </>
        }
      >
        <p>{t('equip.deleteWarning')}</p>
        <p className="mono">{device.label}</p>
      </Modal>
    </>
  );
}
