import React, { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { api } from './client';
import type { Equipment, QrPayload } from './types';
import { useAuth } from './auth';
import { useLanguage } from './i18n';
import { formatDate, formatNumber } from './format';
import { Card, ErrorNote, Loading, Modal, Notice, StateChip } from './ui';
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

  if (loading) return <Loading />;
  if (error && !device) return <ErrorNote error={error} onRetry={() => void load()} />;
  if (!device) return null;

  const fields: Array<{ label: string; value: React.ReactNode }> = [
    { label: t('equip.partNumber'), value: <span className="mono">{device.partNumber}</span> },
    { label: t('equip.serialNumber'), value: <span className="mono">{device.serialNumber}</span> },
    {
      label: t('equip.range'),
      value: (
        <span dir="ltr" className="ltr-value">
          {device.range}
        </span>
      )
    },
    {
      label: t('equip.accuracy'),
      value: (
        <span dir="ltr" className="ltr-value">
          {device.accuracy}
        </span>
      )
    },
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

          <Card title={t('equip.details')}>
            <dl className="field-grid">
              {fields.map((field) => (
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
