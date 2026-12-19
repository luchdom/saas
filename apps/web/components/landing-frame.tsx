'use client';

import { useEffect, useRef, type ReactNode } from 'react';
import styles from '../app/landing.module.css';

export function LandingFrame({ children }: Readonly<{ children: ReactNode }>) {
  const frame = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const root = frame.current;
    if (!root) return;

    const header = root.querySelector('[data-landing-navigation]');
    function updateHeader() {
      header?.toggleAttribute('data-scrolled', window.scrollY > 12);
    }

    updateHeader();
    window.addEventListener('scroll', updateHeader, { passive: true });

    let observer: IntersectionObserver | undefined;
    if ('IntersectionObserver' in window && !window.matchMedia('(prefers-reduced-motion: reduce)').matches) {
      root.setAttribute('data-animate', '');
      observer = new IntersectionObserver(entries => {
        for (const entry of entries) {
          if (!entry.isIntersecting) continue;
          entry.target.setAttribute('data-visible', '');
          observer?.unobserve(entry.target);
        }
      }, { threshold: 0.1 });
      root.querySelectorAll('[data-landing-reveal], [data-landing-mockup]').forEach(element => observer?.observe(element));
    }

    return () => {
      root.removeAttribute('data-animate');
      observer?.disconnect();
      window.removeEventListener('scroll', updateHeader);
    };
  }, []);

  return <div ref={frame} className={styles.page}>{children}</div>;
}
