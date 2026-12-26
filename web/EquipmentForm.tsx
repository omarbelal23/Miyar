import React, { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { api } from './client';
import type { Department } from './types';
import { useAuth } from './auth';
import { useLanguage } from './i18n';
import { fromDateInputValue, toDateInputValue } from './format';
import { Card, ErrorNote, Field, Loading, PageHeader } from './ui';
import DateField from './DateField';

interface FormState {
  label: string;
  partNumber: string;
  serialNumber: string;
  range: string;
  accuracy: string;
  deviceType: string;
  modelType: string;
  manufacture: string;
  resolution: string;
  departmentId: string;
  calibrationIntervalDays: string;
  lastCalibratedAt: string;
  acceptancePercent: string;
  standardName: string;
  standardCert: string;
  standardDue: string;
  // ---- البيانات الأساسية: the device's own record, as his old system keeps it ----
  deviceCode: string;
  classificationCode: string;
  activityCode: string;
  rankCode: string;
  centreCode: string;
  responsibleName: string;
  responsibleRegisterNumber: string;
  calibrationLocation: string;
  calibrationLocation2: string;
  calibrationWeek: string;
  calibrationYear: string;
  calibrationWeek2: string;
  calibrationYear2: string;
  lastCalibrationDate: string;
  lastCalibrationDate2: string;
  lastReportDate: string;
  purchaseDate: string;
  serviceStartDate: string;
  repairCode: string;
  repairState: string;
  calibratingEngineer: string;
  supplierName: string;
  itemName: string;
  notes: string;
  workshop: string;
  acceptanceCriteria: string;
}

const EMPTY: FormState = {
  label: '',
  partNumber: '',
  serialNumber: '',
  range: '',
  accuracy: '',
  deviceType: '',
  modelType: '',
  manufacture: '',
  resolution: '',
  departmentId: '',
  calibrationIntervalDays: '365',
  lastCalibratedAt: toDateInputValue(new Date().toISOString()),
  acceptancePercent: '',
  standardName: '',
  standardCert: '',
  standardDue: '',
  deviceCode: '',
  classificationCode: '',
  activityCode: '',
  rankCode: '',
  centreCode: '',
  responsibleName: '',
  responsibleRegisterNumber: '',
  calibrationLocation: '',
  calibrationLocation2: '',
  calibrationWeek: '',
  calibrationYear: '',
  calibrationWeek2: '',
  calibrationYear2: '',
  lastCalibrationDate: '',
  lastCalibrationDate2: '',
  lastReportDate: '',
  purchaseDate: '',
  serviceStartDate: '',
  repairCode: '',
  repairState: '',
  calibratingEngineer: '',
  supplierName: '',
  itemName: '',
  notes: '',
  workshop: '',
  acceptanceCriteria: ''
};

export default function EquipmentForm({ mode }: { mode: 'create' | 'edit' }) {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const { t, pick } = useLanguage();
  const { user, isAdmin } = useAuth();
  const [types, setTypes] = useState<string[]>([]);

  useEffect(() => {
    let cancelled = false;
    api.listDeviceTypes()
      .then((rows) => { if (!cancelled) setTypes(rows.map((row) => row.name)); })
      .catch(() => { if (!cancelled) setTypes([]); });
    return () => { cancelled = true; };
  }, []);

  const [form, setForm] = useState<FormState>(EMPTY);
  const [departments, setDepartments] = useState<Department[]>([]);
  const [departmentLabel, setDepartmentLabel] = useState<string>('');
  const [loading, setLoading] = useState(mode === 'edit');
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<unknown>(null);
  const [touched, setTouched] = useState(false);
  const [version, setVersion] = useState<number | undefined>(undefined);

  useEffect(() => {
    api
      .listDepartments()
      .then((list) => {
        setDepartments(list);
        if (mode === 'create' && !isAdmin) {
          setForm((current) => ({
            ...current,
            departmentId: user?.departmentId ? String(user.departmentId) : ''
          }));
          const own = list.find((item) => item.id === user?.departmentId);
          if (own) setDepartmentLabel(pick(own.nameAr, own.nameEn));
        }
      })
      .catch(() => setDepartments([]));
  }, [mode, isAdmin, user?.departmentId, pick]);

  const load = useCallback(async () => {
    if (mode !== 'edit' || !id) return;
    setLoading(true);
    try {
      const device = await api.getEquipment(Number(id));
      setForm({
        label: device.label,
        partNumber: device.partNumber,
        serialNumber: device.serialNumber,
        range: device.range,
        accuracy: device.accuracy,
        deviceType: device.deviceType ?? '',
        modelType: device.modelType ?? '',
        manufacture: device.manufacture ?? '',
        resolution: device.resolution ?? '',
        departmentId: String(device.departmentId),
        calibrationIntervalDays: String(device.calibrationIntervalDays),
        lastCalibratedAt: toDateInputValue(device.lastCalibratedAtUtc),
        acceptancePercent: device.acceptancePercentFs === null || device.acceptancePercentFs === undefined
          ? ''
          : String(device.acceptancePercentFs),
        standardName: device.referenceStandardName ?? '',
        standardCert: device.referenceStandardCertificate ?? '',
        standardDue: device.referenceStandardDueAtUtc ? device.referenceStandardDueAtUtc.slice(0, 10) : '',
        deviceCode: device.deviceCode ?? '',
        classificationCode: device.classificationCode ?? '',
        activityCode: device.activityCode ?? '',
        rankCode: device.rankCode ?? '',
        centreCode: device.centreCode ?? '',
        responsibleName: device.responsibleName ?? '',
        responsibleRegisterNumber: device.responsibleRegisterNumber ?? '',
        calibrationLocation: device.calibrationLocation ?? '',
        calibrationLocation2: device.calibrationLocation2 ?? '',
        calibrationWeek: device.calibrationWeek === null || device.calibrationWeek === undefined ? '' : String(device.calibrationWeek),
        calibrationYear: device.calibrationYear === null || device.calibrationYear === undefined ? '' : String(device.calibrationYear),
        calibrationWeek2: device.calibrationWeek2 === null || device.calibrationWeek2 === undefined ? '' : String(device.calibrationWeek2),
        calibrationYear2: device.calibrationYear2 === null || device.calibrationYear2 === undefined ? '' : String(device.calibrationYear2),
        lastCalibrationDate: toDateInputValue(device.lastCalibrationDate ?? null),
        lastCalibrationDate2: toDateInputValue(device.lastCalibrationDate2 ?? null),
        lastReportDate: toDateInputValue(device.lastReportDate ?? null),
        purchaseDate: toDateInputValue(device.purchaseDate ?? null),
        serviceStartDate: toDateInputValue(device.serviceStartDate ?? null),
        repairCode: device.repairCode ?? '',
        repairState: device.repairState ?? '',
        calibratingEngineer: device.calibratingEngineer ?? '',
        supplierName: device.supplierName ?? '',
        itemName: device.itemName ?? '',
        notes: device.notes ?? '',
        workshop: device.workshop ?? '',
        acceptanceCriteria: device.acceptanceCriteria ?? ''
      });
      setVersion(device.version);
      setDepartmentLabel(pick(device.departmentNameAr, device.departmentNameEn));
    } catch (caught) {
      setError(caught);
    } finally {
      setLoading(false);
    }
  }, [mode, id, pick]);

  useEffect(() => {
    void load();
  }, [load]);

  const set = (key: keyof FormState) => (event: React.ChangeEvent<HTMLInputElement | HTMLSelectElement>) =>
    setForm((current) => ({ ...current, [key]: event.target.value }));

  const interval = Number(form.calibrationIntervalDays);
  // The register leaves the part and serial numbers empty on most rows, so they cannot be
  // required here: the device's label, range and accuracy are what it cannot be without.
  const missing =
    !form.label.trim() ||
    !form.range.trim() ||
    !form.accuracy.trim() ||
    !form.lastCalibratedAt ||
    !Number.isFinite(interval) ||
    interval < 1 ||
    (isAdmin && mode === 'create' && !form.departmentId);

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setTouched(true);
    if (missing) return;

    setSaving(true);
    setError(null);
    try {
      const base = {
        label: form.label.trim(),
        partNumber: form.partNumber.trim(),
        serialNumber: form.serialNumber.trim(),
        range: form.range.trim(),
        accuracy: form.accuracy.trim(),
        deviceType: form.deviceType.trim() || null,
        modelType: form.modelType.trim() || null,
        manufacture: form.manufacture.trim() || null,
        resolution: form.resolution.trim() || null,
        calibrationIntervalDays: interval,
        lastCalibratedAtUtc: fromDateInputValue(form.lastCalibratedAt),
        acceptancePercentFs: form.acceptancePercent.trim() ? Number(form.acceptancePercent) : null,
        referenceStandardName: form.standardName.trim() || null,
        referenceStandardCertificate: form.standardCert.trim() || null,
        referenceStandardDueAtUtc: form.standardDue ? new Date(`${form.standardDue}T12:00:00Z`).toISOString() : null,
        // البيانات الأساسية. Empty stays null: the register leaves these blank and the page prints
        // a dash, which is the truth about the field rather than a zero dressed as a value.
        deviceCode: form.deviceCode.trim() || null,
        classificationCode: form.classificationCode.trim() || null,
        activityCode: form.activityCode.trim() || null,
        rankCode: form.rankCode.trim() || null,
        centreCode: form.centreCode.trim() || null,
        responsibleName: form.responsibleName.trim() || null,
        responsibleRegisterNumber: form.responsibleRegisterNumber.trim() || null,
        calibrationLocation: form.calibrationLocation.trim() || null,
        calibrationLocation2: form.calibrationLocation2.trim() || null,
        calibrationWeek: form.calibrationWeek.trim() ? Number(form.calibrationWeek) : null,
        calibrationYear: form.calibrationYear.trim() ? Number(form.calibrationYear) : null,
        calibrationWeek2: form.calibrationWeek2.trim() ? Number(form.calibrationWeek2) : null,
        calibrationYear2: form.calibrationYear2.trim() ? Number(form.calibrationYear2) : null,
        lastCalibrationDate: form.lastCalibrationDate ? fromDateInputValue(form.lastCalibrationDate) : null,
        lastCalibrationDate2: form.lastCalibrationDate2 ? fromDateInputValue(form.lastCalibrationDate2) : null,
        lastReportDate: form.lastReportDate ? fromDateInputValue(form.lastReportDate) : null,
        purchaseDate: form.purchaseDate ? fromDateInputValue(form.purchaseDate) : null,
        serviceStartDate: form.serviceStartDate ? fromDateInputValue(form.serviceStartDate) : null,
        repairCode: form.repairCode.trim() || null,
        repairState: form.repairState.trim() || null,
        calibratingEngineer: form.calibratingEngineer.trim() || null,
        supplierName: form.supplierName.trim() || null,
        itemName: form.itemName.trim() || null,
        notes: form.notes.trim() || null,
        workshop: form.workshop.trim() || null,
        acceptanceCriteria: form.acceptanceCriteria.trim() || null,
        ...(mode === 'edit' && version !== undefined ? { version } : {})
      };

      if (mode === 'create') {
        const created = await api.createEquipment({
          ...base,
          departmentId: form.departmentId ? Number(form.departmentId) : user?.departmentId ?? null
        });
        navigate(`/equipment/${created.id}`, { replace: true });
      } else if (id) {
        const updated = await api.updateEquipment(Number(id), base);
        navigate(`/equipment/${updated.id}`, { replace: true });
      }
    } catch (caught) {
      setError(caught);
      setSaving(false);
    }
  };

  if (loading) return <Loading />;

  return (
    <>
      <div className="crumbs">
        <Link to="/equipment" className="link-quiet">
          {t('equip.title')}
        </Link>
        <span aria-hidden="true">/</span>
        <span>{mode === 'create' ? t('equip.new') : t('equip.edit')}</span>
      </div>

      <PageHeader
        title={mode === 'create' ? t('equip.new') : t('equip.edit')}
        lead={mode === 'create' ? t('equip.newLead') : t('equip.editLead')}
      />

      {error ? <ErrorNote error={error} /> : null}

      <form onSubmit={submit} noValidate>
        <Card>
          <div className="form-grid">
            <Field label={t('equip.label')} required>
              <input className="input" value={form.label} onChange={set('label')} required />
            </Field>

            <Field label={t('equip.partNumber')}>
              <input className="input mono" dir="ltr" value={form.partNumber} onChange={set('partNumber')} />
            </Field>

            <Field label={t('equip.serialNumber')}>
              <input className="input mono" dir="ltr" value={form.serialNumber} onChange={set('serialNumber')} />
            </Field>

            <Field label={t('equip.range')} required>
              <input className="input" value={form.range} onChange={set('range')} required />
            </Field>

            <Field label={t('equip.deviceType')}>
              <select className="input" value={form.deviceType} onChange={set('deviceType')}>
                <option value="">{t('equip.deviceType.none')}</option>
                {types.map((name) => (
                  <option key={name} value={name}>{name}</option>
                ))}
              </select>
            </Field>

            <Field label={t('equip.modelType')}>
              <input className="input" value={form.modelType} onChange={set('modelType')} />
            </Field>

            <Field label={t('equip.manufacture')}>
              <input className="input" value={form.manufacture} onChange={set('manufacture')} />
            </Field>

            <Field label={t('equip.resolution')}>
              <input className="input" value={form.resolution} onChange={set('resolution')} />
            </Field>

            <Field label={t('equip.accuracy')} required>
              <input className="input" value={form.accuracy} onChange={set('accuracy')} required />
            </Field>

            <p className="tiny muted span-all">{t('equip.accuracyHint')}</p>

            <Field label={t('equip.acceptancePercent')}>
              <input
                className="input mono"
                dir="ltr"
                inputMode="decimal"
                value={form.acceptancePercent}
                onChange={set('acceptancePercent')}
              />
            </Field>

            <p className="tiny muted span-all">{t('equip.acceptanceHint')}</p>

            <Field label={t('equip.standard')}>
              <input className="input" value={form.standardName} onChange={set('standardName')} />
            </Field>

            <Field label={t('equip.standardCert')}>
              <input className="input mono" dir="ltr" value={form.standardCert} onChange={set('standardCert')} />
            </Field>

            <DateField
              label={t('equip.standardDue')}
              value={form.standardDue}
              onChange={(value) => setForm((current) => ({ ...current, standardDue: value }))}
            />

            <p className="tiny muted span-all">{t('equip.standardHint')}</p>

            {mode === 'create' && isAdmin ? (
              <Field label={t('equip.department')} required>
                <select className="input" value={form.departmentId} onChange={set('departmentId')} required>
                  <option value="">—</option>
                  {departments.map((department) => (
                    <option key={department.id} value={String(department.id)}>
                      {pick(department.nameAr, department.nameEn)}
                    </option>
                  ))}
                </select>
              </Field>
            ) : (
              <Field label={t('equip.department')}>
                <input className="input" value={departmentLabel} readOnly disabled />
              </Field>
            )}

            <Field label={t('equip.interval')} required>
              <input
                className="input"
                type="number"
                min={1}
                max={3650}
                dir="ltr"
                value={form.calibrationIntervalDays}
                onChange={set('calibrationIntervalDays')}
                required
              />
            </Field>

            <DateField
              label={t('equip.lastCalibrated')}
              value={form.lastCalibratedAt}
              onChange={(iso) => setForm((current) => ({ ...current, lastCalibratedAt: iso }))}
            />
          </div>

          {touched && missing ? (
            <p className="form-error">{t('common.required')}</p>
          ) : null}


        {/* البيانات الأساسية: every field the device page prints, now fillable here. A field a
            person can read but cannot type is a field that only ever arrives by import, and the
            lab has to be able to complete a device from this screen. */}
        <Card title={t('equip.record')} style={{ marginTop: 18 }}>
          <p className="tiny muted" style={{ marginBottom: 12 }}>{t('equip.recordFormLead')}</p>
          <div className="form-grid">
            <Field label={t('rec.deviceCode')}>
              <input className="input mono" dir="ltr" value={form.deviceCode} onChange={set('deviceCode')} />
            </Field>
            <Field label={t('rec.classification')}>
              <input className="input mono" dir="ltr" value={form.classificationCode} onChange={set('classificationCode')} />
            </Field>
            <Field label={t('rec.activityCode')}>
              <input className="input mono" dir="ltr" value={form.activityCode} onChange={set('activityCode')} />
            </Field>
            <Field label={t('rec.rankCode')}>
              <input className="input mono" dir="ltr" value={form.rankCode} onChange={set('rankCode')} />
            </Field>
            <Field label={t('rec.centre')}>
              <input className="input mono" dir="ltr" value={form.centreCode} onChange={set('centreCode')} />
            </Field>
            <Field label={t('rec.responsible')}>
              <input className="input" value={form.responsibleName} onChange={set('responsibleName')} />
            </Field>
            <Field label={t('rec.responsibleNumber')}>
              <input className="input mono" dir="ltr" value={form.responsibleRegisterNumber} onChange={set('responsibleRegisterNumber')} />
            </Field>
            <Field label={t('rec.place1')}>
              <input className="input" value={form.calibrationLocation} onChange={set('calibrationLocation')} />
            </Field>
            <Field label={t('rec.week')}>
              <input className="input mono" dir="ltr" inputMode="numeric" value={form.calibrationWeek} onChange={set('calibrationWeek')} />
            </Field>
            <Field label={t('rec.year')}>
              <input className="input mono" dir="ltr" inputMode="numeric" value={form.calibrationYear} onChange={set('calibrationYear')} />
            </Field>
            <DateField
              label={`${t('rec.place1')} · ${t('rec.lastDate')}`}
              value={form.lastCalibrationDate}
              onChange={(value) => setForm((current) => ({ ...current, lastCalibrationDate: value }))}
            />
            <Field label={t('rec.place2')}>
              <input className="input" value={form.calibrationLocation2} onChange={set('calibrationLocation2')} />
            </Field>
            <Field label={t('rec.week')}>
              <input className="input mono" dir="ltr" inputMode="numeric" value={form.calibrationWeek2} onChange={set('calibrationWeek2')} />
            </Field>
            <Field label={t('rec.year')}>
              <input className="input mono" dir="ltr" inputMode="numeric" value={form.calibrationYear2} onChange={set('calibrationYear2')} />
            </Field>
            <DateField
              label={`${t('rec.place2')} · ${t('rec.lastDate')}`}
              value={form.lastCalibrationDate2}
              onChange={(value) => setForm((current) => ({ ...current, lastCalibrationDate2: value }))}
            />
            <DateField
              label={t('rec.lastReport')}
              value={form.lastReportDate}
              onChange={(value) => setForm((current) => ({ ...current, lastReportDate: value }))}
            />
            <Field label={t('rec.supplier')}>
              <input className="input" value={form.supplierName} onChange={set('supplierName')} />
            </Field>
            <Field label={t('rec.item')}>
              <input className="input" value={form.itemName} onChange={set('itemName')} />
            </Field>
            <DateField
              label={t('rec.purchase')}
              value={form.purchaseDate}
              onChange={(value) => setForm((current) => ({ ...current, purchaseDate: value }))}
            />
            <DateField
              label={t('rec.serviceStart')}
              value={form.serviceStartDate}
              onChange={(value) => setForm((current) => ({ ...current, serviceStartDate: value }))}
            />
            <Field label={t('rec.repair')}>
              <input className="input mono" dir="ltr" value={form.repairCode} onChange={set('repairCode')} />
            </Field>
            <Field label={t('rec.repairState')}>
              <input className="input" value={form.repairState} onChange={set('repairState')} />
            </Field>
            <Field label={t('rec.calibrator')}>
              <input className="input" value={form.calibratingEngineer} onChange={set('calibratingEngineer')} />
            </Field>
            <Field label={t('rec.acceptance')}>
              <input className="input mono" dir="ltr" value={form.acceptanceCriteria} onChange={set('acceptanceCriteria')} />
            </Field>
            <Field label={t('rec.workshop')}>
              <input className="input" value={form.workshop} onChange={set('workshop')} />
            </Field>
            <Field label={t('rec.notes')}>
              <input className="input" value={form.notes} onChange={set('notes')} />
            </Field>
          </div>
        </Card>

          <div className="form-actions">
            <button type="submit" className="btn btn-primary" disabled={saving}>
              {saving ? t('common.saving') : t('action.save')}
            </button>
            <Link className="btn btn-ghost" to={mode === 'edit' && id ? `/equipment/${id}` : '/equipment'}>
              {t('action.cancel')}
            </Link>
          </div>
        </Card>
      </form>
    </>
  );
}
