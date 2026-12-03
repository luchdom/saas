'use client';

import { useId, useRef, useState } from 'react';
import {
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogContentText,
  DialogTitle,
  IconButton,
  MenuItem
} from '@mui/material';
import { CloseIcon, LogoutIcon } from './pos-icons';
import styles from './sign-out-confirmation.module.css';

export function SignOutConfirmationDialog({
  open,
  onClose
}: Readonly<{
  open: boolean;
  onClose: () => void;
}>) {
  const titleId = useId();
  const descriptionId = useId();

  return (
    <Dialog
      aria-describedby={descriptionId}
      aria-labelledby={titleId}
      maxWidth={false}
      onClose={onClose}
      open={open}
      slotProps={{
        backdrop: { className: styles.backdrop },
        paper: { className: styles.modal }
      }}
      transitionDuration={{ enter: 180, exit: 150 }}>
      <div className={styles.header}>
        <DialogTitle className={styles.title} id={titleId}>Sign out?</DialogTitle>
        <IconButton
          aria-label="Close sign out confirmation"
          className={styles.closeButton}
          disableRipple
          onClick={onClose}>
          <CloseIcon aria-hidden="true" />
        </IconButton>
      </div>
      <DialogContent className={styles.body}>
        <DialogContentText className={styles.bodyText} id={descriptionId}>
          You&apos;ll need to sign in again to get back to the register.
        </DialogContentText>
      </DialogContent>
      <DialogActions className={styles.footer}>
        <Button className={`${styles.actionButton} ${styles.cancelButton}`} disableRipple onClick={onClose}>Cancel</Button>
        <Button className={`${styles.actionButton} ${styles.confirmButton}`} component="a" disableRipple href="/auth/logout">Sign out</Button>
      </DialogActions>
    </Dialog>
  );
}

export function SignOutMenuItem({
  className,
  dangerClassName,
  onRequestConfirmation
}: Readonly<{
  className: string;
  dangerClassName: string;
  onRequestConfirmation: () => void;
}>) {
  return (
    <MenuItem
      className={`${className} ${dangerClassName}`}
      component="button"
      onClick={onRequestConfirmation}
      type="button">
      <LogoutIcon aria-hidden="true" />
      Sign out
    </MenuItem>
  );
}

export function SignOutButton({ className }: Readonly<{ className: string }>) {
  const [open, setOpen] = useState(false);
  const triggerRef = useRef<HTMLButtonElement>(null);

  const close = () => {
    setOpen(false);
    window.requestAnimationFrame(() => triggerRef.current?.focus());
  };

  return (
    <>
      <button className={className} onClick={() => setOpen(true)} ref={triggerRef} type="button">Sign out</button>
      <SignOutConfirmationDialog onClose={close} open={open} />
    </>
  );
}
