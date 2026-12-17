import React from 'react';
import type { Equipment } from './types';
import { useLanguage } from './i18n';
import { formatNumber } from './format';

/** "12 days left" / "due today" / "6 days overdue", always next to the date it refers to. */
export function DueText({ device }: { device: Equipment }) {
  const { t, lang } = useLanguage();
  const days = device.daysUntilDue;

  if (device.nextDueAtUtc === null || days === null || days === undefined) {
    return <span className="due due-none">{t('equip.noDue')}</span>;
  }

  if (days > 0) {
    return <span className={`due due-${device.state}`}>{t('equip.daysLeft', { n: formatNumber(days, lang) })}</span>;
  }

  if (days === 0) {
    return <span className="due due-DueSoon">{t('equip.dueToday')}</span>;
  }

  return (
    <span className="due due-Overdue">
      {t('equip.overdueBy', { n: formatNumber(Math.abs(days), lang) })}
    </span>
  );
}
