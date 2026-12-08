'use client';

import { Button, InputAdornment } from '@mui/material';
import { useId, useRef, useState, type ReactNode } from 'react';
import { parseDecimalInput } from '../lib/catalog-management-contracts';
import { DialogFrame } from './ui/dialog-frame';
import { Field } from './ui/field';

export function SaleCustomTip({
  value, pending, unavailable, feedback, onApply, onClose
}: Readonly<{
  value: number | null;
  pending: boolean;
  unavailable?: boolean;
  feedback?: ReactNode;
  onApply: (amount: number) => void;
  onClose: () => void;
}>) {
  const [input, setInput] = useState(value === null ? '' : String(value).replace('.', ','));
  const [error, setError] = useState('');
  const inputRef = useRef<HTMLInputElement>(null);
  const form = useId();
  return <DialogFrame compact open title="Custom tip" initialFocusRef={inputRef}
    onClose={onClose} stackActions actions={<>
      <Button onClick={onClose}>Cancel</Button>
      <Button disabled={pending || unavailable} form={form} type="submit" variant="contained">Apply tip</Button>
    </>}>
    {feedback}
    <form id={form} noValidate onSubmit={event => {
      event.preventDefault();
      if (pending || unavailable) return;
      const amount = parseDecimalInput(input, 2, 1_000_000);
      if (amount === null) {
        setError('Enter an amount from R$ 0,00 to R$ 1.000.000,00 with up to two decimal places.');
        inputRef.current?.focus();
        return;
      }
      onApply(amount);
    }}>
      <Field fullWidth required label="Tip amount" value={input} inputRef={inputRef}
        onChange={event => { setInput(event.target.value); setError(''); }}
        error={!!error} helperText={error} slotProps={{
          htmlInput: { inputMode: 'decimal', maxLength: 10 },
          input: { startAdornment: <InputAdornment position="start">R$</InputAdornment> }
        }} sx={{ mt: 1 }} />
    </form>
  </DialogFrame>;
}
