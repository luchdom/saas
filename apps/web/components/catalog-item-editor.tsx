'use client';

import { Alert, Box, Button, IconButton, InputAdornment, Stack, Typography } from '@mui/material';
import { useId, useRef, useState, type FormEvent } from 'react';
import {
  catalogIconNames, catalogTileColors, MAXIMUM_CATALOG_PRICE, parseDecimalInput, pricingModeText,
  type CatalogIconKey, type CatalogTileColor, type ItemInput, type ManagedItem, type ManagedType,
  type TaxRate, type WriteResult
} from '../lib/catalog-management-contracts';
import { CatalogTileIcon } from './catalog-tile';
import { CheckIcon } from './pos-icons';
import { DialogCancelButton, DialogFrame } from './ui/dialog-frame';
import { Field } from './ui/field';
import styles from './catalog-management.module.css';

export function CatalogItemEditor({
  type, item, rates, pricesIncludeTax, onClose, onSave, onConflict
}: Readonly<{
  type: ManagedType;
  item?: ManagedItem;
  rates: readonly TaxRate[];
  pricesIncludeTax: boolean;
  onClose: () => void;
  onSave: (item: ItemInput) => Promise<WriteResult<ManagedItem>>;
  onConflict: () => void;
}>) {
  const formId = useId();
  const formRef = useRef<HTMLFormElement>(null);
  const nameRef = useRef<HTMLInputElement>(null);
  const pendingRef = useRef(false);
  const [name, setName] = useState(item?.name ?? '');
  const [price, setPrice] = useState(item?.price == null ? '' : String(item.price));
  const [brand, setBrand] = useState(item?.brand ?? '');
  const [stockQuantity, setStock] = useState(String(item?.stockQuantity ?? 0));
  const [durationMinutes, setDuration] = useState(String(item?.durationMinutes ?? 30));
  const [taxRateId, setTaxRateId] = useState(item?.taxRateId ?? '');
  const [icon, setIcon] = useState<CatalogIconKey>(item?.icon ?? (type === 'Service' ? 'service' : 'product'));
  const [tileColor, setTileColor] = useState<CatalogTileColor>(item?.tileColor ?? (type === 'Service' ? '#fce7f3' : '#e0f2fe'));
  const [pending, setPending] = useState(false);
  const [fields, setFields] = useState<Record<string, string>>({});
  const [failure, setFailure] = useState<string | null>(null);
  const [conflict, setConflict] = useState(false);

  function showErrors(errors: Record<string, string>) {
    setFields(errors);
    const names = ['name', 'price', 'brand', 'stockQuantity', 'durationMinutes', 'taxRateId'];
    const first = names.find(name => errors[name]);
    if (first) requestAnimationFrame(() => {
      const field = formRef.current?.elements.namedItem(first);
      if (field instanceof HTMLElement) field.focus();
    });
  }

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (pendingRef.current || conflict) return;
    setFailure(null);
    const errors: Record<string, string> = {};
    const amount = parseDecimalInput(price, 2, MAXIMUM_CATALOG_PRICE);
    const stock = stockQuantity.trim() ? Number(stockQuantity) : null;
    const duration = Number(durationMinutes);
    if (!name.trim()) errors.name = 'Enter an item name.';
    if (amount === null) errors.price = 'Enter a BRL amount from 0 to 1,000,000 with up to two decimal places.';
    if (!rates.some(tax => tax.id === taxRateId)) errors.taxRateId = 'Choose a saved tax rate.';
    if (type === 'Product' && stock !== null && (!/^\d+$/.test(stockQuantity.trim()) || stock > 2_147_483_647)) errors.stockQuantity = 'Enter a nonnegative whole number.';
    if (type === 'Service' && (!/^\d+$/.test(durationMinutes.trim()) || duration <= 0 || duration > 2_147_483_647)) errors.durationMinutes = 'Enter a positive number of minutes.';
    if (Object.keys(errors).length || amount === null) {
      showErrors(errors);
      return;
    }
    pendingRef.current = true;
    setPending(true);
    setFields({});
    try {
      const result = await onSave({ type, name: name.trim(), price: amount, taxRateId,
        brand: type === 'Product' ? brand.trim() || null : null, stockQuantity: type === 'Product' ? stock : null,
        durationMinutes: type === 'Service' ? duration : null, icon, tileColor });
      if (result.outcome === 'invalid') {
        showErrors(result.fields);
        const visible = ['name', 'price', 'brand', 'stockQuantity', 'durationMinutes', 'taxRateId'];
        const other = Object.entries(result.fields).filter(([key]) => !visible.includes(key)).map(([, message]) => message);
        if (other.length || Object.keys(result.fields).length === 0) setFailure(other.join(' ') || 'Check the item and try again.');
      }
      if (result.outcome === 'conflict') {
        setFailure('This item has changed. Reload the category before editing it again.');
        setConflict(true);
      }
      if (result.outcome === 'forbidden') setFailure('Access to Catalog changed. Reopen it from the current shop.');
      if (result.outcome === 'retry') setFailure('The item could not be saved. Try again.');
    } catch {
      setFailure('The item could not be saved. Try again.');
    } finally {
      setPending(false);
      pendingRef.current = false;
    }
  }

  const close = () => { if (!pendingRef.current) onClose(); };
  return (
    <DialogFrame open compact stackActions title={`${item ? 'Edit' : 'New'} ${type.toLowerCase()}`} closeLabel="Close item editor" onClose={close} closeDisabled={pending} initialFocusRef={nameRef}
      actions={<>
        <DialogCancelButton onClick={close} disabled={pending} />
        {conflict ? <Button variant="contained" onClick={onConflict}>Reload category</Button> :
          <Button variant="contained" type="submit" form={formId} disabled={pending || !rates.length}>
            {pending ? 'Saving…' : item ? 'Save changes' : 'Add item'}
          </Button>}
      </>}>
      <form id={formId} ref={formRef} onSubmit={save} noValidate className={styles.editor}>
        {failure ? <Alert severity="error">{failure}</Alert> : null}
        <div className={styles.fieldRow}>
          <Field stacked id={`${formId}-name`} name="name" label="Name" required inputRef={nameRef} value={name} onChange={e => setName(e.target.value)}
            slotProps={{ htmlInput: { maxLength: 160 } }} error={!!fields.name} helperText={fields.name} disabled={pending}/>
          <Field stacked id={`${formId}-price`} name="price" label="Price" required value={price} onChange={e => setPrice(e.target.value)}
            slotProps={{ htmlInput: { inputMode: 'decimal' }, input: { startAdornment: <InputAdornment position="start">R$</InputAdornment> } }}
            error={!!fields.price} helperText={fields.price || pricingModeText(pricesIncludeTax)} disabled={pending}/>
        </div>
        {type === 'Product' ? <div className={styles.fieldRow}>
          <Field stacked id={`${formId}-brand`} label="Brand / subtitle" name="brand" value={brand} onChange={e => setBrand(e.target.value)}
            slotProps={{ htmlInput: { maxLength: 160 } }} error={!!fields.brand} helperText={fields.brand} disabled={pending}/>
          <Field stacked id={`${formId}-stock`} label="Stock qty" name="stockQuantity" value={stockQuantity} onChange={e => setStock(e.target.value)}
            slotProps={{ htmlInput: { inputMode: 'numeric' } }} error={!!fields.stockQuantity} helperText={fields.stockQuantity} disabled={pending}/>
        </div> : <Field stacked id={`${formId}-duration`} label="Duration (minutes)" name="durationMinutes" required value={durationMinutes}
          onChange={e => setDuration(e.target.value)} slotProps={{ htmlInput: { inputMode: 'numeric' } }}
          error={!!fields.durationMinutes} helperText={fields.durationMinutes} disabled={pending}/>}
        {rates.length ? (
          <Field stacked id={`${formId}-tax`} label="Tax rate" select name="taxRateId" required value={taxRateId} onChange={e => setTaxRateId(e.target.value)}
            slotProps={{ select: { native: true } }} error={!!fields.taxRateId} helperText={fields.taxRateId} disabled={pending}>
            <option value="" aria-label="Choose a tax rate"/>
            {rates.map(tax => <option key={tax.id} value={tax.id}>{tax.name} ({tax.rate}%)</option>)}
          </Field>
        ) : <Alert severity="info">Register a tax rate in Catalog before adding an item.</Alert>}
        <Stack spacing={0.65} role="group" aria-label="Icon">
          <Typography component="span" fontWeight={700} fontSize={13}>Icon</Typography>
          <Box className={styles.tileOptions}>
            {(Object.entries(catalogIconNames) as [CatalogIconKey, string][]).map(([key, label]) => (
              <IconButton key={key} className={styles.tileChoice} aria-label={label} title={label}
                aria-pressed={icon === key} disabled={pending} onClick={() => setIcon(key)}>
                <CatalogTileIcon icon={key}/>
              </IconButton>
            ))}
          </Box>
        </Stack>
        <Stack spacing={0.65} role="group" aria-label="Tile color">
          <Typography component="span" fontWeight={700} fontSize={13}>Tile color</Typography>
          <Box className={styles.tileOptions}>
            {(Object.entries(catalogTileColors) as [CatalogTileColor, string][]).map(([color, label]) => (
              <IconButton key={color} className={styles.tileChoice} aria-label={label} title={label} style={{ backgroundColor: color, color: '#232833' }}
                aria-pressed={tileColor === color} disabled={pending} onClick={() => setTileColor(color)}>
                {tileColor === color ? <CheckIcon/> : null}
              </IconButton>
            ))}
          </Box>
        </Stack>
      </form>
    </DialogFrame>
  );
}
