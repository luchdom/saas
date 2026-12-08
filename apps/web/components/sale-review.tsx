'use client';

import { Button, Stack, Typography } from '@mui/material';
import { useRef, type ReactNode } from 'react';
import { saleMoney, saleUnits, type SaleRegister } from '../lib/sale-draft-contracts';
import { SaleAmounts } from './current-sale';
import { DialogFrame } from './ui/dialog-frame';
import { LoadingState } from './ui/loading-state';
import { NoticeBanner } from './ui/notice-banner';

export type SaleReviewQuote = {
  revision: SaleRegister;
  previousTotal: number;
};

export function SaleReview({
  quote, pending, feedback, onClose
}: Readonly<{
  quote: SaleReviewQuote | null;
  pending: boolean;
  feedback?: ReactNode;
  onClose: () => void;
}>) {
  const intro = useRef<HTMLDivElement>(null);
  const ticket = quote?.revision.active;
  const unavailable = ticket?.lines.filter(line => !line.available) ?? [];
  const ready = !!ticket && unavailable.length === 0;
  const count = ticket ? saleUnits(ticket) : 0;
  return <DialogFrame open title="Review sale" onClose={onClose} initialFocusRef={intro} stackActions
    actions={<Button onClick={onClose} variant={ready ? 'contained' : 'outlined'}>{ready ? 'Done' : 'Back to sale'}</Button>}>
    <div ref={intro} tabIndex={-1}>
      {pending ? <LoadingState label="Checking sale totals…" /> : null}
      {feedback}
      {ticket ? <Stack spacing={1.5} sx={{ pt: 0.5 }}>
        <Typography color="text.secondary">
          {ticket.customer?.fullName ?? 'Walk-in'} · {count} {count === 1 ? 'item' : 'items'}
        </Typography>
        {ticket.pricingChanged ? <NoticeBanner severity="warning">
          Prices or taxes changed. Review the updated total.
          {quote.previousTotal !== ticket.total ? ` Previous total ${saleMoney(quote.previousTotal)}.` : ''}
        </NoticeBanner> : null}
        {unavailable.length > 0 ? <NoticeBanner severity="warning">
          Remove or correct unavailable items before using this quote.
          <ul>{unavailable.map(line => <li key={line.id}>{line.name}</li>)}</ul>
        </NoticeBanner> : null}
        <Stack spacing={0.25} sx={{ textAlign: 'center', py: 1.5 }}>
          <Typography color="text.secondary">{ready ? 'Amount due' : 'Last quoted total'}</Typography>
          <Typography variant="h1" component="p" aria-live="polite" sx={{ overflowWrap: 'anywhere' }}>
            {saleMoney(ticket.total)}
          </Typography>
        </Stack>
        <SaleAmounts ticket={ticket} />
      </Stack> : null}
    </div>
  </DialogFrame>;
}
