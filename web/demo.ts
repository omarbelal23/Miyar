import { useEffect, useState } from 'react';
import { api, type DemoInfo } from './client';

/**
 * Asked once per page load, shared by the sign-in page and the header. A demo build shows the
 * open account and a badge; every other build gets enabled=false and shows neither.
 */
let cached: DemoInfo | null = null;
let pending: Promise<DemoInfo> | null = null;

export function useDemo(): DemoInfo | null {
  const [info, setInfo] = useState<DemoInfo | null>(cached);

  useEffect(() => {
    if (cached) {
      setInfo(cached);
      return;
    }

    if (!pending) {
      pending = api.demo().catch(() => ({ enabled: false }) as DemoInfo);
    }

    let live = true;
    pending.then((value) => {
      cached = value;
      if (live) setInfo(value);
    });

    return () => {
      live = false;
    };
  }, []);

  return info;
}
