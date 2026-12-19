'use client';

import { Box, Button, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { CurrentSale, type SalePickerTarget } from '../../components/current-sale';
import { ParkedSales } from '../../components/parked-sales';
import { SaleCustomTip } from '../../components/sale-custom-tip';
import { SaleReview } from '../../components/sale-review';
import { PersonPickerRow } from '../../components/people/person-picker-row';
import { DialogFrame } from '../../components/ui/dialog-frame';
import type { CatalogItem } from '../../lib/catalog-contracts';
import type { ClientChoice, StaffChoice } from '../../lib/people-contracts';
import type { ParkedSale, SaleLine, SaleTicket } from '../../lib/sale-draft-contracts';

const product: SaleLine = {
  id: 'product', catalogItemId: 'notebook', type: 'Product', name: 'Botanical notebook', quantity: 2,
  unitPrice: 22, subtotal: 40, tax: 4, total: 44, provider: null, available: true
};
const service: SaleLine = {
  id: 'service', catalogItemId: 'wrapping', type: 'Service', name: 'Gift wrapping', quantity: 1,
  unitPrice: 11, subtotal: 10, tax: 1, total: 11, available: true,
  provider: { id: 'alex', fullName: 'Alex Santos', title: 'Service provider', avatarColor: '#7c3aed' }
};
/** Fictional catalog facts for the ticket rows; the notebook shows the low-stock warning. */
const catalogMedia: ReadonlyMap<string, CatalogItem> = new Map([
  ['notebook', {
    id: 'notebook', type: 'Product', name: 'Botanical notebook', description: null, displayAmount: 22, currency: 'BRL',
    imageUrl: null, metadata: 'Low stock', isAvailable: true
  }],
  ['wrapping', {
    id: 'wrapping', type: 'Service', name: 'Gift wrapping', description: null, displayAmount: 11, currency: 'BRL',
    imageUrl: null, metadata: '15 min', isAvailable: true
  }]
]);
const customerExample: ClientChoice = {
  id: 'marina', fullName: 'Marina Souza', tag: 'New', avatarColor: '#db2777', email: 'client@example.test'
};
const staffExample: StaffChoice = {
  id: 'ana', fullName: 'Ana Costa', title: 'Gift wrapping', avatarColor: '#2563eb'
};
const parkedTicket: ParkedSale = {
  id: 'parked', ticketNumber: 1, parkedAtUtc: '2026-12-07T17:20:00Z', customerName: 'Marina Souza',
  unitCount: 3, total: 57, itemNames: [product.name, service.name]
};

export function SaleExamples() {
  const [lines, setLines] = useState([product, service]);
  const [customer, setCustomer] = useState<ClientChoice | null>(null);
  const [recipient, setRecipient] = useState(service.provider);
  const [picker, setPicker] = useState<SalePickerTarget | null>(null);
  const [tip, setTip] = useState({ mode: 'percent', value: 20 } as Pick<SaleTicket['tip'], 'mode' | 'value'>);
  const [dialog, setDialog] = useState<'parked' | 'review' | 'tip' | null>(null);
  const [parked, setParked] = useState([parkedTicket]);
  const subtotal = lines.reduce((sum, line) => sum + line.subtotal, 0);
  const tax = lines.reduce((sum, line) => sum + line.tax, 0);
  const tipBase = lines.find(line => line.type === 'Service')?.subtotal || subtotal;
  const amount = tip.mode === 'percent' ? Math.round(tipBase * tip.value) / 100 : tip.value;
  const ticket: SaleTicket = {
    id: 'example', customer, lines, subtotal, tax, total: subtotal + tax + amount,
    tip: { ...tip, amount, recipient }, pricesIncludeTax: false, pricingChanged: false
  };

  return <>
    <Stack direction="row" gap={1} useFlexGap flexWrap="wrap" sx={{ mb: 2 }}>
      <Button variant="outlined" onClick={() => { setLines([product, service]); setTip({ mode: 'percent', value: 20 }); }}>Reset example</Button>
      <Button variant="outlined" onClick={() => setLines([])}>Empty sale</Button>
      <Button variant="outlined" onClick={() => setLines([{ ...product, available: false }, service])}>Unavailable item</Button>
      <Button variant="outlined" onClick={() => setDialog('parked')}>Parked sales</Button>
    </Stack>
    <Box sx={{ width: 'min(100%, 420px)', height: 675, border: 1, borderColor: 'divider' }}>
      <CurrentSale ticket={ticket} catalogMedia={catalogMedia} onPick={setPicker} onCustomTip={() => setDialog('tip')} onReview={() => setDialog('review')}
        onCommand={command => {
          if (command.kind === 'SetTip') setTip({ mode: command.tipMode, value: command.tipValue });
          if (command.kind === 'RemoveLine') setLines(lines.filter(line => line.id !== command.lineId));
          if (command.kind === 'Clear') { setLines([]); setCustomer(null); setRecipient(null); setTip({ mode: 'none', value: 0 }); }
          if (command.kind === 'Park') { setParked([parkedTicket]); setLines([]); }
          if (command.kind === 'ChangeQuantity') setLines(lines.flatMap(line => {
            if (line.id !== command.lineId) return [line];
            const quantity = line.quantity + command.delta;
            return quantity > 0 ? [{ ...line, quantity, subtotal: 20 * quantity, tax: 2 * quantity, total: 22 * quantity }] : [];
          }));
        }} />
    </Box>
    <Typography color="text.secondary" sx={{ mt: 1 }}>Sample ticket data</Typography>
    {picker ? <DialogFrame open compact title={picker.kind === 'client' ? 'Select customer'
      : picker.kind === 'tip' ? 'Attribute tip to' : 'Assign provider'} onClose={() => setPicker(null)}>
      {picker.kind === 'client' ? <PersonPickerRow kind="client" fullName={customerExample.fullName}
        color={customerExample.avatarColor} detail={customerExample.tag} selected={!!customer} onSelect={() => {
          setCustomer(customerExample);
          setPicker(null);
        }} /> : <PersonPickerRow kind="staff" fullName={staffExample.fullName}
        color={staffExample.avatarColor} detail={staffExample.title}
        selected={(picker.kind === 'tip' ? recipient : lines.find(line => line.id === picker.lineId)?.provider)?.id === staffExample.id}
        onSelect={() => {
          if (picker.kind === 'tip') setRecipient(staffExample);
          else setLines(lines.map(line => line.id === picker.lineId ? { ...line, provider: staffExample } : line));
          setPicker(null);
        }} />}
    </DialogFrame> : null}
    {dialog === 'parked' ? <ParkedSales tickets={parked} active={lines.length > 0} busy={false}
      onClose={() => setDialog(null)} onResume={() => { setLines([product, service]); setDialog(null); }}
      onDiscard={() => { setParked([]); setDialog(null); }} /> : null}
    {dialog === 'review' ? <SaleReview quote={{ revision: { active: ticket, version: 1, parked }, previousTotal: ticket.total }}
      pending={false} onClose={() => setDialog(null)} /> : null}
    {dialog === 'tip' ? <SaleCustomTip value={tip.mode === 'amount' ? tip.value : null} pending={false} onClose={() => setDialog(null)}
      onApply={value => { setTip({ mode: value ? 'amount' : 'none', value }); setDialog(null); }} /> : null}
  </>;
}
