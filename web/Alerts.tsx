import React, { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { api } from './client';
import type { Equipment, Fault } from './types';
import { useLanguage } from './i18n';
import { formatDate } from './format';
import { Card, EmptyState, ErrorNote, Loading, PageHeader, StateChip } from './ui';
import CalibrationWizard from './CalibrationWizard';

/**
 * Everything that needs a person today, in one place and in the order it hurts: devices whose
 * certificate has already lapsed, devices with an open fault, devices that lapse this week, and
 * devices that are out of service. The overview shows the shape of the lab; this is the work
 * queue, and it carries the one button that clears an item.
 */
export default function Alerts() {
  const { t, pick, lang } = useLanguage();

  const [overdue, setOverdue] = useState<Equipment[] | null>(null);
  const [dueSoon, setDueSoon] = useState<Equipment[] | null>(null);
  const [outOfService, setOutOfService] = useState<Equipment[] | null>(null);
  const [faults, setFaults] = useState<Fault[] | null>(null);
  const [error, setError] = useState<unknown>(null);
  const [wizardOpen, setWizardOpen] = useState(false);

  const load = useCallback(async () => {
    try {
      const [late, soon, out, open] = await Promise.all([
        api.listEquipment({ state: 'Overdue', page: 1, pageSize: 50 } as never),
        api.listEquipment({ state: 'DueSoon', page: 1, pageSize: 50 } as never),
        api.listEquipment({ state: 'OutOfService', page: 1, pageSize: 50 } as never),
        api.listFaults({ status: 'open', page: 1, pageSize: 50 })
      ]);
      setOverdue(late.items);
      setDueSoon(soon.items);
      setOutOfService(out.items);
      setFaults(open.items);
      setError(null);
    } catch (caught) {
      setError(caught);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  if (error) return <ErrorNote error={error} onRetry={() => void load()} />;
  if (!overdue || !dueSoon || !outOfService || !faults) return <Loading label={t('common.loading')} />;

  const total = overdue.length + dueSoon.length + outOfService.length + faults.length;

  // The line above the list names only what is actually on the page. Promising an open-faults
  // section that is not there reads as a missing section, not as good news.
  const present = [
    overdue.length > 0 ? t('alerts.cat.overdue') : '',
    faults.length > 0 ? t('alerts.cat.faults') : '',
    dueSoon.length > 0 ? t('alerts.cat.dueSoon') : '',
    outOfService.length > 0 ? t('alerts.cat.outOfService') : ''
  ].filter(Boolean);

  const joined = present.length <= 1
    ? present.join('')
    : lang === 'ar'
      ? `${present.slice(0, -1).join('، ')}، و${present[present.length - 1]}`
      : `${present.slice(0, -1).join(', ')} and ${present[present.length - 1]}`;

  const leadHead = total === 1
    ? t('alerts.lead.one')
    : total === 2
      ? t('alerts.lead.two')
      : total <= 10
        ? t('alerts.lead.few', { n: total })
        : t('alerts.lead.many', { n: total });

  const lead = total === 0 ? t('alerts.clear') : `${leadHead}${joined}.`;

  const deviceRow = (device: Equipment) => (
    <Link className="row-link" key={device.id} to={`/equipment/${device.id}`}>
      <span className="row-main">
        <span className="row-title mono">{device.label}</span>
        <span className="row-sub">{pick(device.departmentNameAr, device.departmentNameEn)}</span>
      </span>
      <span className="row-side">
        <StateChip state={device.state} />
        <span className={`row-days ${device.daysUntilDue !== null && device.daysUntilDue < 0 ? 'is-late' : ''}`}>
          {device.daysUntilDue === null
            ? '—'
            : device.daysUntilDue < 0
              ? t('dash.daysLate', { n: Math.abs(device.daysUntilDue) })
              : t('dash.daysLeft', { n: device.daysUntilDue })}
        </span>
      </span>
    </Link>
  );

  return (
    <div className="page page-alerts">
      <PageHeader
        title={t('alerts.title')}
        lead={lead}
        actions={
          <button type="button" className="btn btn-primary" onClick={() => setWizardOpen(true)}>
            <span className="btn-plus">+</span>
            {t('wiz.open')}
          </button>
        }
      />

      {total === 0 ? (
        <Card>
          <EmptyState title={t('alerts.clearTitle')} hint={t('alerts.clearHint')} />
        </Card>
      ) : (
        <>
          {overdue.length > 0 ? (
            <Card title={t('alerts.overdue', { n: overdue.length })}>
              <div className="row-list">{overdue.map(deviceRow)}</div>
            </Card>
          ) : null}

          {faults.length > 0 ? (
            <Card title={t('alerts.faults', { n: faults.length })}>
              <div className="row-list">
                {faults.map((fault) => (
                  <Link className="row-link" key={fault.id} to={`/equipment/${fault.equipmentId}`}>
                    <span className="row-main">
                      <span className="row-title mono">{fault.equipmentLabel}</span>
                      <span className="row-sub">{fault.description}</span>
                    </span>
                    <span className="row-side">
                      <span className="pill pill-danger">{t('fault.open')}</span>
                      <span className="row-days">{formatDate(fault.reportedAtUtc, lang)}</span>
                    </span>
                  </Link>
                ))}
              </div>
            </Card>
          ) : null}

          {dueSoon.length > 0 ? (
            <Card title={t('alerts.dueSoon', { n: dueSoon.length })}>
              <div className="row-list">{dueSoon.map(deviceRow)}</div>
            </Card>
          ) : null}

          {outOfService.length > 0 ? (
            <Card title={t('alerts.outOfService', { n: outOfService.length })}>
              <div className="row-list">{outOfService.map(deviceRow)}</div>
            </Card>
          ) : null}
        </>
      )}

      <CalibrationWizard open={wizardOpen} onClose={() => setWizardOpen(false)} onRecorded={() => void load()} />
    </div>
  );
}
