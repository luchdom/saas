'use client';

import { Alert, Button, Stack, Typography } from '@mui/material';
import { useRef, useState } from 'react';
import type { WriteResult } from '../lib/catalog-management-contracts';
import { DialogCancelButton, DialogFrame } from './ui/dialog-frame';

export function ArchiveCatalogDialog({ name, onClose, onConfirm, onConflict }: Readonly<{
  name: string; onClose: () => void; onConfirm: () => Promise<WriteResult<null>>; onConflict: () => void
}>) {
  const [pending, setPending] = useState(false);
  const pendingRef = useRef(false);
  const cancelRef = useRef<HTMLButtonElement>(null);
  const [error, setError] = useState('');
  const [conflict, setConflict] = useState(false);

  async function confirm() {
    if (pendingRef.current || conflict) return;
    pendingRef.current = true;
    setPending(true);
    setError('');
    try {
      const result = await onConfirm();
      if (result.outcome === 'conflict') {
        setConflict(true);
        setError('This item has changed. Reload the category before trying again.');
      } else if (result.outcome !== 'accepted') {
        setError(result.outcome === 'forbidden' ? 'Access to Catalog changed. Reopen it from the current shop.' : 'The item could not be archived. Try again.');
      }
    } catch {
      setError('The item could not be archived. Try again.');
    } finally {
      setPending(false);
      pendingRef.current = false;
    }
  }

  const close = () => { if (!pendingRef.current) onClose(); };
  return <DialogFrame open compact stackActions title="Archive item?" closeLabel="Close archive confirmation" onClose={close} closeDisabled={pending} initialFocusRef={cancelRef}
    actions={<>
      <DialogCancelButton ref={cancelRef} onClick={close} disabled={pending} />
      {conflict ? <Button variant="contained" onClick={onConflict}>Reload category</Button> :
        <Button variant="contained" color="error" disabled={pending} onClick={() => void confirm()}>{pending ? 'Archiving…' : 'Archive'}</Button>}
    </>}>
    <Stack spacing={1.5}>
      <Typography><strong>{name}</strong> will no longer appear in Sell.</Typography>
      {error ? <Alert severity="error">{error}</Alert> : null}
    </Stack>
  </DialogFrame>;
}
