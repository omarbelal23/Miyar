import React from 'react';
import { useLanguage } from './i18n';

/**
 * Skeletons: the shape of the page, before the page.
 *
 * He asked for the loading state to be the page itself in grey rather than a spinner in the middle.
 * A spinner says "something is happening"; a skeleton says "this is what is arriving, and it will
 * land here". The blocks below are the same sizes as the real content, so nothing jumps when the
 * data arrives, and the header, the mark and the language switch are already real above them.
 *
 * Each page passes its own kind, so the grey matches that page and not a generic list.
 */
export type SkeletonKind =
  | 'dashboard'
  | 'list'
  | 'record'
  | 'report'
  | 'cards'
  | 'form';

function Block({
  h = 12,
  w = '100%',
  r = 8,
  className = ''
}: {
  h?: number | string;
  w?: number | string;
  r?: number;
  className?: string;
}) {
  return (
    <span
      className={`skeleton ${className}`.trim()}
      style={{ display: 'block', height: typeof h === 'number' ? `${h}px` : h, width: typeof w === 'number' ? `${w}px` : w, borderRadius: r }}
    />
  );
}

/** A card: the frame the real card will use, with its title and two or three lines inside. */
function CardBlock({ lines = 3, tall = false }: { lines?: number; tall?: boolean }) {
  return (
    <div className="sk-card">
      <Block h={14} w="38%" />
      <div className="sk-lines">
        {Array.from({ length: lines }).map((_, index) => (
          <Block key={index} h={11} w={index === lines - 1 ? '62%' : '100%'} />
        ))}
      </div>
      {tall ? <Block h={120} r={12} /> : null}
    </div>
  );
}

/** The KPI row: the big number's own height, so the row does not resize when it lands. */
function KpiRow({ count = 4 }: { count?: number }) {
  return (
    <div className="sk-kpis">
      {Array.from({ length: count }).map((_, index) => (
        <div className="sk-kpi" key={index}>
          <Block h={30} w="55%" r={8} />
          <Block h={11} w="80%" />
          <Block h={9} w="62%" />
        </div>
      ))}
    </div>
  );
}

/** A table: the header band and the rows, one bar per row, the same height as a real row. */
function RowsBlock({ rows = 8 }: { rows?: number }) {
  return (
    <div className="sk-table">
      <div className="sk-row sk-row-head">
        <Block h={10} w="22%" />
        <Block h={10} w="16%" />
        <Block h={10} w="18%" />
        <Block h={10} w="14%" />
      </div>
      {Array.from({ length: rows }).map((_, index) => (
        <div className="sk-row" key={index}>
          <Block h={12} w={`${70 - (index % 3) * 12}%`} />
          <Block h={12} w="60%" />
          <Block h={12} w="45%" />
          <Block h={12} w="38%" />
        </div>
      ))}
    </div>
  );
}

/** A record page: its blocks in the order the real ones appear. */
function RecordBlock() {
  return (
    <div className="sk-stack">
      <div className="sk-card">
        <Block h={16} w="30%" />
        <div className="sk-grid">
          {Array.from({ length: 6 }).map((_, index) => (
            <div className="sk-field" key={index}>
              <Block h={9} w="48%" />
              <Block h={13} w="82%" />
            </div>
          ))}
        </div>
      </div>
      <CardBlock lines={4} />
      <CardBlock lines={2} />
    </div>
  );
}

export default function Skeleton({ kind = 'cards', rows = 8 }: { kind?: SkeletonKind; rows?: number }) {
  const { t } = useLanguage();

  return (
    <div className={`sk-page sk-${kind}`} role="status" aria-live="polite" aria-busy="true">
      {/* The title band is grey too, but the page header above it is real: the mark, the language
          switch and the navigation never wait for data. */}
      <div className="sk-head">
        <Block h={26} w="42%" r={10} />
        <Block h={11} w="66%" />
      </div>

      {kind === 'dashboard' ? (
        <>
          <KpiRow count={4} />
          <div className="sk-two">
            <CardBlock lines={2} tall />
            <CardBlock lines={2} tall />
          </div>
          <CardBlock lines={2} tall />
        </>
      ) : null}

      {kind === 'list' ? (
        <>
          <div className="sk-toolbar">
            <Block h={38} w="46%" r={10} />
            <Block h={38} w="26%" r={10} />
            <Block h={38} w="18%" r={10} />
          </div>
          <RowsBlock rows={rows} />
        </>
      ) : null}

      {kind === 'record' ? <RecordBlock /> : null}

      {kind === 'report' ? (
        <>
          <KpiRow count={4} />
          <CardBlock lines={2} tall />
          <CardBlock lines={2} tall />
        </>
      ) : null}

      {kind === 'cards' ? (
        <div className="sk-two">
          <CardBlock lines={3} />
          <CardBlock lines={3} />
        </div>
      ) : null}

      {kind === 'form' ? (
        <div className="sk-card">
          <Block h={16} w="34%" />
          <div className="sk-grid">
            {Array.from({ length: 8 }).map((_, index) => (
              <div className="sk-field" key={index}>
                <Block h={9} w="40%" />
                <Block h={34} w="100%" r={10} />
              </div>
            ))}
          </div>
        </div>
      ) : null}

      <span className="sr-only">{t('common.loading')}</span>
    </div>
  );
}
