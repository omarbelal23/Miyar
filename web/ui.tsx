import React, { useEffect } from 'react';
import { ApiError } from './client';
import type { CalibrationState } from './types';
import { useLanguage, type MessageKey } from './i18n';
import { formatNumber } from './format';

const STATE_LABEL: Record<CalibrationState, MessageKey> = {
  InService: 'state.InService',
  DueSoon: 'state.DueSoon',
  Overdue: 'state.Overdue',
  OutOfService: 'state.OutOfService',
  NotRecorded: 'state.NotRecorded'
};

export function StateChip({ state }: { state: CalibrationState }) {
  const { t } = useLanguage();
  return <span className={`chip chip-${state}`}>{t(STATE_LABEL[state] ?? 'state.InService')}</span>;
}

export function PageHeader({
  title,
  lead,
  actions
}: {
  title: string;
  lead?: string;
  actions?: React.ReactNode;
}) {
  return (
    <div className="page-head">
      <div>
        <h1>{title}</h1>
        {lead ? <p className="page-lead">{lead}</p> : null}
      </div>
      {actions ? <div className="page-actions">{actions}</div> : null}
    </div>
  );
}

export function Card({
  title,
  actions,
  children,
  className = '',
  style
}: {
  title?: string;
  actions?: React.ReactNode;
  children: React.ReactNode;
  className?: string;
  style?: React.CSSProperties;
}) {
  return (
    <section className={`card ${className}`.trim()} style={style}>
      {title || actions ? (
        <header className="card-head">
          {title ? <h2>{title}</h2> : <span />}
          {actions ? <div className="card-actions">{actions}</div> : null}
        </header>
      ) : null}
      {children}
    </section>
  );
}

export function Notice({
  tone = 'info',
  children
}: {
  tone?: 'info' | 'success' | 'danger' | 'warn';
  children: React.ReactNode;
}) {
  return (
    <div className={`notice notice-${tone}`} role={tone === 'danger' ? 'alert' : 'status'}>
      {children}
    </div>
  );
}

export function Loading({ label }: { label?: string }) {
  const { t } = useLanguage();
  return (
    <div className="loading" role="status">
      <span className="spinner" aria-hidden="true" />
      <span>{label ?? t('common.loading')}</span>
    </div>
  );
}

export function ErrorNote({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const { t } = useLanguage();

  const detail =
    error instanceof ApiError
      ? error.detail
      : error instanceof Error && error.message
        ? error.message
        : t('common.error');

  return (
    <div className="notice notice-danger" role="alert">
      <div>
        <strong>{t('common.error')}</strong>
        <p>{detail}</p>
      </div>
      {onRetry ? (
        <button type="button" className="btn btn-ghost" onClick={onRetry}>
          {t('action.retry')}
        </button>
      ) : null}
    </div>
  );
}

export function EmptyState({
  title,
  hint,
  action
}: {
  title: string;
  hint?: string;
  action?: React.ReactNode;
}) {
  return (
    <div className="empty">
      <p className="empty-title">{title}</p>
      {hint ? <p className="empty-hint">{hint}</p> : null}
      {action}
    </div>
  );
}

export function Pager({
  page,
  pageSize,
  totalCount,
  onPage
}: {
  page: number;
  pageSize: number;
  totalCount: number;
  onPage: (page: number) => void;
}) {
  const { t, lang } = useLanguage();
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
  if (totalCount === 0) return null;

  const from = (page - 1) * pageSize + 1;
  const to = Math.min(page * pageSize, totalCount);

  return (
    <div className="pager">
      <span className="pager-count">
        <span dir="ltr" className="num-range">
          {formatNumber(from, lang)}–{formatNumber(to, lang)}
        </span>{' '}
        {t('common.of')} {formatNumber(totalCount, lang)}
      </span>
      <div className="pager-buttons">
        <button
          type="button"
          className="btn btn-ghost"
          onClick={() => onPage(page - 1)}
          disabled={page <= 1}
        >
          {t('action.prev')}
        </button>
        <span className="pager-page mono">
          {formatNumber(page, lang)} / {formatNumber(totalPages, lang)}
        </span>
        <button
          type="button"
          className="btn btn-ghost"
          onClick={() => onPage(page + 1)}
          disabled={page >= totalPages}
        >
          {t('action.next')}
        </button>
      </div>
    </div>
  );
}

export function Modal({
  open,
  title,
  onClose,
  children,
  footer,
  wide
}: {
  open: boolean;
  title: string;
  onClose: () => void;
  children: React.ReactNode;
  footer?: React.ReactNode;
  /** A form with a table in it needs the room; a confirm dialog does not. */
  wide?: boolean;
}) {
  const { t } = useLanguage();

  useEffect(() => {
    if (!open) return;
    const onKey = (event: KeyboardEvent) => {
      if (event.key === 'Escape') onClose();
    };
    document.addEventListener('keydown', onKey);
    document.body.classList.add('modal-open');
    return () => {
      document.removeEventListener('keydown', onKey);
      document.body.classList.remove('modal-open');
    };
  }, [open, onClose]);

  if (!open) return null;

  return (
    <div className="modal-backdrop" role="presentation" onMouseDown={(e) => e.target === e.currentTarget && onClose()}>
      <div className={`modal${wide ? ' modal-wide' : ''}`} role="dialog" aria-modal="true" aria-label={title}>
        <header className="modal-head">
          <h2>{title}</h2>
          <button type="button" className="icon-btn" onClick={onClose} aria-label={t('action.close')}>
            ×
          </button>
        </header>
        <div className="modal-body">{children}</div>
        {footer ? <footer className="modal-foot">{footer}</footer> : null}
      </div>
    </div>
  );
}

export function Field({
  label,
  hint,
  required,
  htmlFor,
  children
}: {
  label: string;
  hint?: string;
  required?: boolean;
  htmlFor?: string;
  children: React.ReactNode;
}) {
  return (
    <label className="field" htmlFor={htmlFor}>
      <span className="field-label">
        {label}
        {required ? <span className="req" aria-hidden="true"> *</span> : null}
      </span>
      {children}
      {hint ? <span className="field-hint">{hint}</span> : null}
    </label>
  );
}
