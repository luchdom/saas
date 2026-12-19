'use client';

import { useEffect, useRef, useState } from 'react';
import { createPortal } from 'react-dom';
import { CheckIcon, CloseIcon } from '../pos-icons';
import styles from './toast.module.css';

export type ToastSeverity = 'success' | 'info' | 'warning' | 'error';

const REGION_ID = 'aura-toast-region';
const AUTO_HIDE_MS = 5_000;

function toastRegion() {
  let region = document.getElementById(REGION_ID);
  if (!region) {
    region = document.createElement('div');
    region.id = REGION_ID;
    region.className = styles.region;
    region.dataset.toastRegion = '';
    document.body.append(region);
  }
  return region;
}

function SeverityIcon({ severity }: Readonly<{ severity: ToastSeverity }>) {
  if (severity === 'success') return <CheckIcon className={styles.icon} strokeWidth={2.4} />;
  const mark = severity === 'info' ? 'M12 11v5M12 8h.01' : 'M12 8v5M12 16h.01';
  return (
    <svg className={styles.icon} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.4} strokeLinecap="round" strokeLinejoin="round" aria-hidden="true" focusable="false">
      <circle cx="12" cy="12" r="9" />
      <path d={mark} />
    </svg>
  );
}

/**
 * Floating feedback for confirmations and short-lived outcomes. It never moves
 * page content. Success and info hide after five seconds unless the pointer or
 * keyboard focus is on the toast; warnings and errors stay until dismissed.
 * Pass a new `id` to show the same message again.
 */
export function Toast({
  message,
  severity = 'success',
  onClose,
  id,
  autoHideMs,
  closeLabel = 'Dismiss notification'
}: Readonly<{
  message: string | null | undefined;
  severity?: ToastSeverity;
  onClose?: () => void;
  id?: string | number;
  autoHideMs?: number | null;
  closeLabel?: string;
}>) {
  const key = `${id ?? ''}\u0000${message ?? ''}`;
  const [region, setRegion] = useState<HTMLElement | null>(null);
  const [closedKey, setClosedKey] = useState<string | null>(null);
  const [paused, setPaused] = useState(false);
  const closeHandler = useRef(onClose);
  closeHandler.current = onClose;
  const visible = Boolean(message) && closedKey !== key;
  const duration = autoHideMs === undefined
    ? (severity === 'success' || severity === 'info' ? AUTO_HIDE_MS : null)
    : autoHideMs;

  useEffect(() => setRegion(toastRegion()), []);

  useEffect(() => {
    if (!message) setClosedKey(null);
  }, [message]);

  useEffect(() => {
    if (!visible || paused || duration === null) return;
    const timer = window.setTimeout(() => {
      setClosedKey(key);
      closeHandler.current?.();
    }, duration);
    return () => window.clearTimeout(timer);
  }, [duration, key, paused, visible]);

  if (!region || !visible) return null;

  const urgent = severity === 'error';
  return createPortal(
    <div
      className={styles.toast}
      data-severity={severity}
      data-toast
      role={urgent ? 'alert' : 'status'}
      aria-live={urgent ? 'assertive' : 'polite'}
      aria-atomic="true"
      onMouseEnter={() => setPaused(true)}
      onMouseLeave={() => setPaused(false)}
      onFocus={() => setPaused(true)}
      onBlur={() => setPaused(false)}>
      <SeverityIcon severity={severity} />
      <span className={styles.message}>{message}</span>
      <button
        className={styles.close}
        type="button"
        aria-label={closeLabel}
        title={closeLabel}
        onClick={() => {
          setClosedKey(key);
          setPaused(false);
          closeHandler.current?.();
        }}>
        <CloseIcon aria-hidden="true" />
      </button>
    </div>,
    region
  );
}
