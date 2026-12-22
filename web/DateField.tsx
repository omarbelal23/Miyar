import React, { useEffect, useState } from 'react';
import { useLanguage } from './i18n';
import { Field } from './ui';

/**
 * A date, typed the way the lab writes it: day, month, year.
 *
 * The native date input shows "2026-12-21" or "12/21/2026" depending on the browser's locale,
 * which sits badly in an Arabic screen and is easy to read backwards. This keeps the value ISO
 * upward, shows it as 21/12/2026, takes the digits straight from a phone keypad, and prints the
 * date back in words underneath so a mistyped month is caught before it is saved.
 */
export default function DateField({
  value,
  onChange,
  label,
  hint
}: {
  value: string;
  onChange: (iso: string) => void;
  label?: string;
  hint?: string;
}) {
  const { t, lang } = useLanguage();
  const [text, setText] = useState(() => toDisplay(value));
  const [invalid, setInvalid] = useState(false);

  // The screen can move the date on its own (today on open, the device's interval on reset).
  useEffect(() => {
    setText((current) => (fromDisplay(current) === value ? current : toDisplay(value)));
    setInvalid(false);
  }, [value]);

  const commit = (raw: string) => {
    const digits = raw.replace(/\D/g, '').slice(0, 8);
    const grouped =
      digits.length > 4
        ? digits.slice(0, 2) + '/' + digits.slice(2, 4) + '/' + digits.slice(4)
        : digits.length > 2
          ? digits.slice(0, 2) + '/' + digits.slice(2)
          : digits;
    setText(grouped);

    if (grouped.length < 10) {
      setInvalid(false);
      return;
    }

    const [day, month, year] = grouped.split('/').map(Number);
    const candidate = new Date(Date.UTC(year, month - 1, day));
    const real =
      candidate.getUTCFullYear() === year &&
      candidate.getUTCMonth() === month - 1 &&
      candidate.getUTCDate() === day;

    if (!real) {
      setInvalid(true);
      return;
    }

    setInvalid(false);
    onChange(candidate.toISOString().slice(0, 10));
  };

  const spoken = /^\d{4}-\d{2}-\d{2}$/.test(value) ? formatLongDate(value, lang) : '';

  return (
    <Field label={label ?? t('field.date')} hint={hint}>
      <input
        className={'input ltr' + (invalid ? ' is-invalid' : '')}
        inputMode="numeric"
        autoComplete="off"
        placeholder="dd/mm/yyyy"
        value={text}
        onChange={(event) => commit(event.target.value)}
        aria-invalid={invalid}
      />
      {invalid ? (
        <span className="field-error">{t('field.dateInvalid')}</span>
      ) : spoken ? (
        <span className="field-hint">{spoken}</span>
      ) : null}
    </Field>
  );
}

function toDisplay(iso: string): string {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(iso);
  return match ? match[3] + '/' + match[2] + '/' + match[1] : '';
}

function fromDisplay(text: string): string {
  const match = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(text);
  return match ? match[3] + '-' + match[2] + '-' + match[1] : '';
}

function formatLongDate(iso: string, lang: string): string {
  const date = new Date(iso + 'T00:00:00Z');
  if (Number.isNaN(date.getTime())) return '';
  try {
    return new Intl.DateTimeFormat(lang === 'ar' ? 'ar-EG-u-nu-latn' : 'en-GB', {
      weekday: 'long',
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC'
    }).format(date);
  } catch {
    return iso;
  }
}
