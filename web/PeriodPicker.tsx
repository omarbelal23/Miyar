import React, { useEffect, useRef, useState } from 'react';
import { useLanguage } from './i18n';
import { formatPlainDate } from './format';
import DateField from './DateField';

/**
 * One control for "which period", used everywhere a period is chosen.
 *
 * The shape is a button that says the period it is set to, and a panel that opens under it: a year
 * you step through, twelve months, and "السنة كلها". Exact dates live behind one line inside the
 * panel, so two date fields are never standing on the page waiting to be understood. A person who
 * learns this once should not have to learn a second control on the next screen.
 */
export type PeriodMode = 'year' | 'month' | 'days';

export type Period = {
  mode: PeriodMode;
  year: number;
  /** 1-12 in month mode, null for a whole year. */
  month: number | null;
  /** yyyy-mm-dd; filled for every mode, so a caller that only wants a range never has to work it out. */
  from: string;
  to: string;
};

const MONTH_KEYS = [
  'month.1', 'month.2', 'month.3', 'month.4', 'month.5', 'month.6',
  'month.7', 'month.8', 'month.9', 'month.10', 'month.11', 'month.12'
] as const;

const iso = (date: Date) => date.toISOString().slice(0, 10);

export function periodFor(year: number, month: number | null, from?: string, to?: string): Period {
  if (from && to) {
    return { mode: 'days', year, month: null, from, to };
  }
  if (month !== null) {
    const start = new Date(Date.UTC(year, month - 1, 1));
    const end = new Date(Date.UTC(year, month, 0));
    return { mode: 'month', year, month, from: iso(start), to: iso(end) };
  }
  return { mode: 'year', year, month: null, from: iso(new Date(Date.UTC(year, 0, 1))), to: iso(new Date(Date.UTC(year, 11, 31))) };
}

export default function PeriodPicker({
  value,
  onChange,
  allowDays = true,
  label
}: {
  value: Period;
  onChange: (next: Period) => void;
  allowDays?: boolean;
  label?: string;
}) {
  const { t, lang } = useLanguage();
  const [open, setOpen] = useState(false);
  const [daysOpen, setDaysOpen] = useState(value.mode === 'days');
  const [draftFrom, setDraftFrom] = useState(value.from);
  const [draftTo, setDraftTo] = useState(value.to);
  const box = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!open) return;
    const onDown = (event: MouseEvent) => {
      if (box.current && !box.current.contains(event.target as Node)) setOpen(false);
    };
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') setOpen(false);
    };
    document.addEventListener('mousedown', onDown);
    document.addEventListener('keydown', onKey);
    return () => {
      document.removeEventListener('mousedown', onDown);
      document.removeEventListener('keydown', onKey);
    };
  }, [open]);

  const monthName = (month: number) => t(MONTH_KEYS[month - 1]);

  const buttonText =
    value.mode === 'year'
      ? `${t('period.wholeYear')} · ${value.year}`
      : value.mode === 'month'
        ? `${monthName(value.month ?? 1)} ${value.year}`
        : `${formatPlainDate(value.from, lang)} — ${formatPlainDate(value.to, lang)}`;

  const apply = (next: Period) => {
    onChange(next);
    setOpen(false);
  };

  const step = (delta: number) =>
    apply(
      value.mode === 'days'
        ? periodFor(value.year + delta, null)
        : periodFor(value.year + delta, value.mode === 'month' ? value.month : null)
    );

  const thisMonth = () => {
    const now = new Date();
    apply(periodFor(now.getFullYear(), now.getMonth() + 1));
  };
  const lastMonth = () => {
    const now = new Date();
    const base = new Date(Date.UTC(now.getFullYear(), now.getMonth() - 1, 1));
    apply(periodFor(base.getUTCFullYear(), base.getUTCMonth() + 1));
  };
  const thisYear = () => apply(periodFor(new Date().getFullYear(), null));

  return (
    <div className="period-picker" ref={box}>
      <span className="period-picker-label">{label ?? t('period.pick')}</span>
      <button
        type="button"
        className={`period-btn ${open ? 'is-open' : ''}`}
        onClick={() => setOpen((current) => !current)}
        aria-haspopup="dialog"
        aria-expanded={open}
      >
        <span>{buttonText}</span>
        <span className="period-caret" aria-hidden="true">▾</span>
      </button>

      {open ? (
        <div className="period-panel" role="dialog" aria-label={t('period.pick')}>
          <div className="period-year">
            <button type="button" className="period-arrow" onClick={() => step(-1)} aria-label={t('period.prevYear')}>
              ‹
            </button>
            <span className="period-year-value mono">{value.year}</span>
            <button type="button" className="period-arrow" onClick={() => step(1)} aria-label={t('period.nextYear')}>
              ›
            </button>
          </div>

          <div className="period-months">
            {MONTH_KEYS.map((key, index) => {
              const month = index + 1;
              const active = value.mode === 'month' && value.month === month;
              return (
                <button
                  key={key}
                  type="button"
                  className={`period-month ${active ? 'is-active' : ''}`}
                  onClick={() => apply(periodFor(value.year, month))}
                >
                  {t(key)}
                </button>
              );
            })}
          </div>

          <button
            type="button"
            className={`period-whole ${value.mode === 'year' ? 'is-active' : ''}`}
            onClick={() => apply(periodFor(value.year, null))}
          >
            {t('period.wholeYear')}
          </button>

          <div className="period-shortcuts">
            <button type="button" onClick={thisMonth}>{t('period.thisMonth')}</button>
            <button type="button" onClick={lastMonth}>{t('period.lastMonth')}</button>
            <button type="button" onClick={thisYear}>{t('period.thisYear')}</button>
          </div>

          {allowDays ? (
            <div className="period-days">
              {daysOpen ? (
                <>
                  <div className="period-days-fields">
                    <DateField label={t('period.from')} value={draftFrom} onChange={setDraftFrom} />
                    <DateField label={t('period.to')} value={draftTo} onChange={setDraftTo} />
                  </div>
                  <button
                    type="button"
                    className="btn btn-primary btn-sm"
                    onClick={() => apply(periodFor(Number(draftFrom.slice(0, 4)), null, draftFrom, draftTo))}
                  >
                    {t('period.apply')}
                  </button>
                </>
              ) : (
                <button type="button" className="period-days-toggle" onClick={() => setDaysOpen(true)}>
                  {t('period.exactDays')}
                </button>
              )}
            </div>
          ) : null}
        </div>
      ) : null}
    </div>
  );
}
