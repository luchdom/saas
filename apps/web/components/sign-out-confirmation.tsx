'use client';

import { useId, useRef, useState } from 'react';
import { Button, MenuItem } from '@mui/material';
import { LogoutIcon } from './pos-icons';
import { DialogCancelButton, DialogFrame } from './ui/dialog-frame';
import styles from './sign-out-confirmation.module.css';

export function SignOutConfirmationDialog({
  open,
  onClose
}: Readonly<{
  open: boolean;
  onClose: () => void;
}>) {
  const descriptionId = useId();

  return (
    <DialogFrame
      compact
      stackActions
      title="Sign out?"
      describedBy={descriptionId}
      closeLabel="Close sign out confirmation"
      onClose={onClose}
      open={open}
      actions={<>
        <DialogCancelButton onClick={onClose} />
        <Button className={styles.confirmButton} color="error" variant="contained" href="/auth/logout">Sign out</Button>
      </>}>
      <p className={styles.bodyText} id={descriptionId}>You&apos;ll need to sign in again to get back to the register.</p>
    </DialogFrame>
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
