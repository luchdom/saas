'use client';

import { Alert, Button, Stack, Typography } from '@mui/material';
import { useRef, useState } from 'react';
import type { PeopleResult, PersonKind } from '../../lib/people-contracts';
import { DialogCancelButton, DialogFrame } from '../ui/dialog-frame';

export function PersonArchiveDialog({ name, kind, onClose, onConfirm, onConflict }: Readonly<{
  name: string;
  kind: PersonKind;
  onClose: () => void;
  onConfirm: () => Promise<PeopleResult<null>>;
  onConflict: () => void;
}>) {
  const pendingRef = useRef(false);
  const cancelRef = useRef<HTMLButtonElement>(null);
  const [pending, setPending] = useState(false);
  const [error, setError] = useState('');
  const [conflict, setConflict] = useState(false);

  async function confirm() {
    if (pendingRef.current || conflict) return;
    pendingRef.current = true;
    setPending(true);
    setError('');
    try {
      const result = await onConfirm();
      if (result.outcome === 'conflict' || result.outcome === 'missing') {
        setConflict(true);
        setError('This profile changed. Reload the directory before trying again.');
      } else if (result.outcome !== 'accepted') {
        setError(result.outcome === 'forbidden' ? 'Directory access changed.' : 'The profile could not be archived. Try again.');
      }
    } catch {
      setError('The profile could not be archived. Try again.');
    } finally {
      setPending(false);
      pendingRef.current = false;
    }
  }

  const close = () => { if (!pendingRef.current) onClose(); };
  const destination = kind === 'client' ? 'the directory or customer picker' : 'the directory or provider picker';
  return <DialogFrame open compact title={`Archive ${kind}?`} closeLabel="Close archive confirmation" initialFocusRef={cancelRef}
    onClose={close} closeDisabled={pending}
    actions={<>
      <DialogCancelButton ref={cancelRef} onClick={close} disabled={pending} />
      {conflict ? <Button variant="contained" onClick={onConflict}>Reload directory</Button> :
        <Button variant="contained" color="error" disabled={pending} onClick={() => void confirm()}>{pending ? 'Archiving…' : 'Archive'}</Button>}
    </>}>
    <Stack spacing={1.5}>
      <Typography><strong>{name}</strong> will no longer appear in {destination}.</Typography>
      {error ? <Alert severity="error">{error}</Alert> : null}
    </Stack>
  </DialogFrame>;
}
