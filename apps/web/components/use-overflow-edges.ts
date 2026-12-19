'use client';

import { useCallback, useEffect, useRef, useState, type RefObject } from 'react';

export interface OverflowEdges { start: boolean; end: boolean }

/** Reports whether a horizontally scrolling element has hidden content before or after the visible area. */
export function useOverflowEdges<T extends HTMLElement>(): [RefObject<T | null>, OverflowEdges] {
  const ref = useRef<T | null>(null);
  const [edges, setEdges] = useState<OverflowEdges>({ start: false, end: false });

  const measure = useCallback(() => {
    const element = ref.current;
    if (!element) return;
    const start = element.scrollLeft > 1;
    const end = element.scrollLeft + element.clientWidth < element.scrollWidth - 1;
    setEdges(current => (current.start === start && current.end === end ? current : { start, end }));
  }, []);

  useEffect(() => {
    const element = ref.current;
    if (!element) return;
    measure();
    element.addEventListener('scroll', measure, { passive: true });
    const observer = typeof ResizeObserver === 'undefined' ? null : new ResizeObserver(measure);
    observer?.observe(element);
    for (const child of Array.from(element.children)) observer?.observe(child);
    void document.fonts?.ready.then(measure);
    return () => {
      element.removeEventListener('scroll', measure);
      observer?.disconnect();
    };
  }, [measure]);

  return [ref, edges];
}
