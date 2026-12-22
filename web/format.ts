import type { Lang } from './client';

/** Latin digits in both languages: this is an operations tool, and Arabic-Indic digits in a
 *  serial number or a count are harder to scan than the ones on the device label. */
const locale = (lang: Lang): string => (lang === 'ar' ? 'ar-EG-u-nu-latn' : 'en-GB');

/** The API's date-times are UTC but arrive without a zone suffix ("2026-11-20T21:41:30.33").
 *  Without the Z, JavaScript would read them as local time and shift the clock. */
function parseUtc(iso: string): Date {
  const hasZone = /[zZ]$|[+-]\d{2}:?\d{2}$/.test(iso);
  return new Date(hasZone ? iso : `${iso}Z`);
}

export function formatDate(iso: string | null | undefined, lang: Lang): string {
  if (!iso) return '—';
  const date = parseUtc(iso);
  if (Number.isNaN(date.getTime())) return '—';
  try {
    return new Intl.DateTimeFormat(locale(lang), {
      day: '2-digit',
      month: 'short',
      year: 'numeric'
    }).format(date);
  } catch {
    return date.toISOString().slice(0, 10);
  }
}

/**
 * The audit screen reads in lab time on a 24-hour clock: "19:02" next to a sentence that says
 * 19:02, never "07:02 م" beside it. A trail where the column and the sentence disagree is a trail
 * a person stops believing.
 */
export function formatDateTime24(iso: string | null | undefined, lang: Lang): string {
  if (!iso) return '—';
  const date = parseUtc(iso);
  if (Number.isNaN(date.getTime())) return '—';
  try {
    return new Intl.DateTimeFormat(locale(lang), {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
      hour12: false
    }).format(date);
  } catch {
    return date.toISOString().slice(0, 16).replace('T', ' ');
  }
}

/** The clock alone, on the same 24-hour reading as the audit trail: the calibration's time. */
export function formatTime(iso: string | null | undefined, lang: Lang): string {
  if (!iso) return '—';
  const date = parseUtc(iso);
  if (Number.isNaN(date.getTime())) return '—';
  try {
    return new Intl.DateTimeFormat(locale(lang), {
      hour: '2-digit',
      minute: '2-digit',
      hour12: false
    }).format(date);
  } catch {
    return date.toISOString().slice(11, 16);
  }
}

export function formatDateTime(iso: string | null | undefined, lang: Lang): string {
  if (!iso) return '—';
  const date = parseUtc(iso);
  if (Number.isNaN(date.getTime())) return '—';
  try {
    return new Intl.DateTimeFormat(locale(lang), {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit'
    }).format(date);
  } catch {
    return date.toISOString().slice(0, 16).replace('T', ' ');
  }
}

export function formatNumber(value: number | null | undefined, lang: Lang): string {
  if (value === null || value === undefined) return '—';
  try {
    return new Intl.NumberFormat(locale(lang)).format(value);
  } catch {
    return String(value);
  }
}

/** A plain calendar date (yyyy-mm-dd) written the way every other date on screen is written:
 *  "21 ديسمبر 2026". No zone shift: the value is already the day the person chose. */
export function formatPlainDate(value: string | null | undefined, lang: Lang): string {
  if (!value) return '—';
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
  if (!match) return value;
  const date = new Date(Date.UTC(Number(match[1]), Number(match[2]) - 1, Number(match[3])));
  try {
    return new Intl.DateTimeFormat(locale(lang), {
      day: 'numeric',
      month: 'long',
      year: 'numeric',
      timeZone: 'UTC'
    }).format(date);
  } catch {
    return value;
  }
}

/** The value an <input type="date"> needs, from a UTC timestamp. */
export function toDateInputValue(iso: string | null | undefined): string {
  if (!iso) return '';
  const datePart = iso.slice(0, 10);
  if (/^\d{4}-\d{2}-\d{2}$/.test(datePart)) return datePart;
  const date = parseUtc(iso);
  if (Number.isNaN(date.getTime())) return '';
  const month = `${date.getUTCMonth() + 1}`.padStart(2, '0');
  const day = `${date.getUTCDate()}`.padStart(2, '0');
  return `${date.getUTCFullYear()}-${month}-${day}`;
}

/** A local calendar date back to the UTC timestamp the API expects. */
export function fromDateInputValue(value: string): string | null {
  if (!value) return null;
  const [year, month, day] = value.split('-').map(Number);
  if (!year || !month || !day) return null;
  return new Date(Date.UTC(year, month - 1, day, 0, 0, 0)).toISOString();
}

/** Saves a blob the browser has already fetched (the certificate needs the bearer token). */
export function downloadBlob(blob: Blob, filename: string): void {
  const url = URL.createObjectURL(blob);
  const link = document.createElement('a');
  link.href = url;
  link.download = filename;
  document.body.appendChild(link);
  link.click();
  link.remove();
  // Give the browser a moment to start the download before the object URL is released.
  setTimeout(() => URL.revokeObjectURL(url), 2000);
}
