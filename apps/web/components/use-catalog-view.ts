'use client';

import { useEffect, useState } from 'react';
import { resolveCatalogView, type CatalogView } from '../lib/catalog-contracts';

const storageKey = 'saas.sell-catalog-view';

export function useCatalogView(defaultView?: CatalogView) {
  const fallback = resolveCatalogView(null, defaultView);
  const [view, setView] = useState(fallback);

  useEffect(() => {
    try {
      const stored = window.localStorage.getItem(storageKey);
      const next = resolveCatalogView(stored, fallback);
      if (stored !== null && stored !== next && process.env.NODE_ENV === 'development') {
        console.warn('Ignoring an invalid Sell catalog view preference.');
      }
      setView(next);
    } catch {
      setView(fallback);
    }
  }, [fallback]);

  function selectView(next: CatalogView) {
    setView(next);
    try { window.localStorage.setItem(storageKey, next); } catch { /* Device preference is optional. */ }
  }

  return [view, selectView] as const;
}
