'use client';

import { Alert, Button, InputAdornment, Stack, Typography } from '@mui/material';
import { useId, useRef, useState, type FormEvent } from 'react';
import { parseDecimalInput, pricingModeText, type TaxRate, type WriteResult } from '../lib/catalog-management-contracts';
import { DialogCancelButton, DialogFrame } from './ui/dialog-frame';
import { Field } from './ui/field';
import { Toast } from './ui/toast';
import styles from './catalog-management.module.css';

export function TaxRatesDialog({ rates, pricesIncludeTax, onClose, onCreate }: Readonly<{
  rates: readonly TaxRate[];
  pricesIncludeTax: boolean;
  onClose: () => void;
  onCreate: (name: string, rate: number) => Promise<WriteResult<TaxRate>>;
}>) {
  const formId = useId();
  const formRef = useRef<HTMLFormElement>(null);
  const nameRef = useRef<HTMLInputElement>(null);
  const pendingRef = useRef(false);
  const [pending, setPending] = useState(false);
  const [name, setName] = useState('');
  const [rateText, setRateText] = useState('');
  const [fields, setFields] = useState<Record<string, string>>({});
  const [failure, setFailure] = useState('');
  const [success, setSuccess] = useState('');

  function showErrors(errors: Record<string, string>) {
    setFields(errors);
    const key = errors.name ? 'name' : errors.rate ? 'rate' : null;
    if (key) {
      const field = formRef.current?.elements.namedItem(key);
      if (field instanceof HTMLElement) field.focus();
    }
  }

  async function create(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (pendingRef.current) return;
    setFailure('');
    setSuccess('');
    const rate = parseDecimalInput(rateText, 4, 100);
    const errors: Record<string, string> = {};
    if (!name.trim()) errors.name = 'Enter a tax name.';
    if (rate === null) errors.rate = 'Enter a rate from 0 to 100 with up to four decimal places.';
    if (Object.keys(errors).length || rate === null) {
      showErrors(errors);
      return;
    }
    pendingRef.current = true;
    setPending(true);
    setFields({});
    try {
      const result = await onCreate(name.trim(), rate);
      if (result.outcome === 'accepted') {
        setName('');
        setRateText('');
        setSuccess(`${result.value.name} added.`);
      } else if (result.outcome === 'invalid') {
        showErrors(result.fields);
        if (!result.fields.name && !result.fields.rate) setFailure('Check the rate and try again.');
      } else if (result.outcome === 'conflict') {
        showErrors({ name: 'A tax rate already uses this name.' });
      } else {
        setFailure(result.outcome === 'forbidden' ? 'Access to Catalog changed. Reopen it from the current shop.' : 'The tax rate could not be saved. Try again.');
      }
    } catch {
      setFailure('The tax rate could not be saved. Try again.');
    } finally {
      setPending(false);
      pendingRef.current = false;
    }
  }

  const close = () => { if (!pendingRef.current) onClose(); };
  return <DialogFrame open compact stackActions title="Tax rates" closeLabel="Close tax rates" onClose={close} closeDisabled={pending} initialFocusRef={nameRef}
    actions={<>
      <DialogCancelButton onClick={close} disabled={pending}>Done</DialogCancelButton>
      <Button type="submit" form={formId} variant="contained" disabled={pending}>{pending ? 'Saving…' : 'Add tax rate'}</Button>
    </>}>
    <Stack spacing={1.5}>
      <Typography color="text.secondary">{pricingModeText(pricesIncludeTax)} at this location.</Typography>
      {rates.length ? <ul className={styles.ratesList}>{rates.map(rate => <li key={rate.id}><span>{rate.name}</span><strong>{rate.rate}%</strong></li>)}</ul> :
        <Typography color="text.secondary">No tax rates yet.</Typography>}
      <form id={formId} ref={formRef} className={styles.editor} onSubmit={create} noValidate>
        {failure ? <Alert severity="error">{failure}</Alert> : null}
        <Toast message={success} onClose={() => setSuccess('')} />
        <div className={styles.fieldRow}>
          <Field stacked id={`${formId}-name`} label="Name" name="name" required inputRef={nameRef} value={name} onChange={e => setName(e.target.value)} disabled={pending}
            slotProps={{ htmlInput: { maxLength: 80 } }} error={!!fields.name} helperText={fields.name}/>
          <Field stacked id={`${formId}-rate`} name="rate" label="Rate" required value={rateText} onChange={e => setRateText(e.target.value)} disabled={pending}
            slotProps={{ htmlInput: { inputMode: 'decimal' }, input: { endAdornment: <InputAdornment position="end">%</InputAdornment> } }}
            error={!!fields.rate} helperText={fields.rate}/>
        </div>
      </form>
    </Stack>
  </DialogFrame>;
}
