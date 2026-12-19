'use client';

import { Button, Dialog, DialogActions, DialogContent, DialogTitle, IconButton, type ButtonProps } from '@mui/material';
import { useId, type RefObject } from 'react';
import { CloseIcon } from '../pos-icons';
import styles from './dialog-frame.module.css';

export function DialogFrame({
  open,
  title,
  subtitle,
  children,
  actions,
  onClose,
  compact = false,
  stackActions = false,
  closeDisabled = false,
  closeLabel = 'Close dialog',
  initialFocusRef,
  narrowActionOrder = 'reverse',
  describedBy
}: Readonly<{
  open: boolean;
  title: string;
  subtitle?: string;
  children: React.ReactNode;
  actions?: React.ReactNode;
  onClose: () => void;
  compact?: boolean;
  stackActions?: boolean;
  closeDisabled?: boolean;
  closeLabel?: string;
  initialFocusRef?: RefObject<HTMLElement | null>;
  narrowActionOrder?: 'source' | 'reverse';
  describedBy?: string;
}>) {
  const titleId = useId();
  return (
    <Dialog
      open={open}
      aria-labelledby={titleId}
      onClose={onClose}
      aria-describedby={describedBy}
      fullWidth
      maxWidth={compact ? false : 'sm'}
      slotProps={{
        backdrop: { className: styles.backdrop },
        paper: {
          className: styles.paper,
          sx: compact ? { width: { xs: 'calc(100vw - 32px)', sm: 480 }, maxWidth: 480, maxHeight: 'calc(100dvh - 48px)', m: { xs: 2, sm: 3 } } : undefined
        },
        transition: initialFocusRef ? { onEntered: () => initialFocusRef.current?.focus() } : undefined
      }}>
      <div className={styles.header}>
        <div>
          <DialogTitle id={titleId} className={styles.title}>{title}</DialogTitle>
          {subtitle ? <p className={styles.subtitle}>{subtitle}</p> : null}
        </div>
        <IconButton aria-label={closeLabel} className={styles.close} disabled={closeDisabled} disableRipple onClick={onClose}>
          <CloseIcon aria-hidden="true" />
        </IconButton>
      </div>
      <DialogContent className={styles.body}>{children}</DialogContent>
      {actions ? (
        <DialogActions
          className={styles.footer}
          disableSpacing
          data-stack-order={stackActions ? narrowActionOrder : undefined}>
          {actions}
        </DialogActions>
      ) : null}
    </Dialog>
  );
}

export function DialogCancelButton({ children = 'Cancel', ...props }: ButtonProps) {
  return <Button {...props} className={styles.cancel} variant="outlined">{children}</Button>;
}
