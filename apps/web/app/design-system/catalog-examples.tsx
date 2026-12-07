'use client';

import { Button, Stack } from '@mui/material';
import { useState } from 'react';
import { ArchiveCatalogDialog } from '../../components/archive-catalog-dialog';
import { CatalogItemEditor } from '../../components/catalog-item-editor';
import { CatalogManagementCard } from '../../components/catalog-management-card';
import { TaxRatesDialog } from '../../components/tax-rates-dialog';
import styles from '../../components/catalog-management.module.css';
import type { ManagedItem, TaxRate } from '../../lib/catalog-management-contracts';

const exampleRate: TaxRate = { id: '11111111-1111-4111-8111-111111111111', name: 'Standard', rate: 10 };
const example: ManagedItem = {
  id: '11111111-1111-4111-8111-111111111112', type: 'Product', name: 'Gift wrapping set', brand: 'Paper Goods',
  price: 100, payablePrice: 110, taxRateId: exampleRate.id, stockQuantity: 12, durationMinutes: null,
  icon: 'gift', tileColor: '#fce7f3', version: 1
};

export function CatalogExamples() {
  const [dialog, setDialog] = useState<'edit' | 'product' | 'service' | 'archive' | 'taxes' | null>(null);
  const [rates, setRates] = useState([exampleRate]);
  const [item, setItem] = useState<ManagedItem | null>(example);
  const close = () => setDialog(null);
  return <>
    <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap" sx={{ mb: 2 }}>
      <Button variant="contained" onClick={() => setDialog('product')}>New product</Button>
      <Button variant="outlined" onClick={() => setDialog('service')}>New service</Button>
      <Button onClick={() => setDialog('taxes')}>Tax rates</Button>
    </Stack>
    {item ? <div className={styles.grid}><CatalogManagementCard item={item} onEdit={() => setDialog('edit')} onArchive={() => setDialog('archive')}/></div> : null}
    {dialog === 'edit' || dialog === 'product' || dialog === 'service' ? <CatalogItemEditor type={dialog === 'service' ? 'Service' : 'Product'}
      item={dialog === 'edit' ? item ?? undefined : undefined} rates={rates} pricesIncludeTax={false} onClose={close} onConflict={close}
      onSave={async input => {
        const rate = rates.find(rate => rate.id === input.taxRateId)?.rate ?? 0;
        const value = { ...example, ...input, payablePrice: Math.round(input.price * (100 + rate)) / 100 };
        setItem(value);
        close();
        return { outcome: 'accepted', value };
      }}/> : null}
    {dialog === 'archive' && item ? <ArchiveCatalogDialog name={item.name} onClose={close} onConflict={close} onConfirm={async () => {
      setItem(null);
      close();
      return { outcome: 'accepted', value: null };
    }}/> : null}
    {dialog === 'taxes' ? <TaxRatesDialog rates={rates} pricesIncludeTax={false} onClose={close} onCreate={async (name, rate) => {
      if (rates.some(item => item.name.toLocaleLowerCase() === name.toLocaleLowerCase())) return { outcome: 'conflict' };
      const value = { id: globalThis.crypto.randomUUID(), name, rate };
      setRates(current => [...current, value]);
      return { outcome: 'accepted', value };
    }}/> : null}
  </>;
}
