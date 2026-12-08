'use client';

import { Button, IconButton, Stack, Typography } from '@mui/material';
import { useRef, type ReactNode } from 'react';
import { saleMoney, type ParkedSale } from '../lib/sale-draft-contracts';
import { TrashIcon } from './pos-icons';
import { ParkedTicketCard } from './pos-primitives';
import { DialogFrame } from './ui/dialog-frame';
import { EmptyState } from './ui/empty-state';

const parkedTime = new Intl.DateTimeFormat('en-US', {
  timeZone: 'America/Sao_Paulo', month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit'
});

export function ParkedSales({
  tickets, active, busy, feedback, onClose, onResume, onDiscard
}: Readonly<{
  tickets: readonly ParkedSale[];
  active: boolean;
  busy: boolean;
  feedback?: ReactNode;
  onClose: () => void;
  onResume: (ticket: ParkedSale) => void;
  onDiscard: (ticket: ParkedSale) => void;
}>) {
  const summary = useRef<HTMLParagraphElement>(null);
  return <DialogFrame compact open title="Parked sales" onClose={onClose} initialFocusRef={summary}>
    <Typography ref={summary} tabIndex={-1} color="text.secondary" sx={{ mb: 1.5 }}>
      {tickets.length} {tickets.length === 1 ? 'ticket' : 'tickets'} on hold
    </Typography>
    {feedback}
    {active && tickets.length > 0 ? <Typography sx={{ mb: 1.5 }}>
      Your current sale will be parked when you resume a ticket.
    </Typography> : null}
    {tickets.length === 0 ? <EmptyState title="No parked sales" description="Sales you park will appear here." /> : <Stack spacing={1.25}>
      {tickets.map(ticket => <ParkedTicketCard key={ticket.id}
        identifier={`${ticket.customerName ?? 'Walk-in'} · #${ticket.ticketNumber}`}
        ageOrStatus={<time dateTime={ticket.parkedAtUtc}>Parked {parkedTime.format(new Date(ticket.parkedAtUtc))}</time>}
        amount={saleMoney(ticket.total)}
        metadata={<Typography variant="body2" color="text.secondary">
          {ticket.unitCount} {ticket.unitCount === 1 ? 'item' : 'items'} · {ticket.itemNames.join(' · ')}
        </Typography>}
        actions={<Stack direction="row" spacing={1} sx={{ mt: 0.5 }}>
          <Button variant="contained" fullWidth disabled={busy} sx={{ minHeight: 44 }}
            onClick={() => onResume(ticket)} aria-label={`Resume ticket #${ticket.ticketNumber}`}>Resume</Button>
          <IconButton disabled={busy} title="Discard" aria-label={`Discard ticket #${ticket.ticketNumber}`}
            sx={{ minWidth: 44, minHeight: 44, border: 1, borderColor: 'divider', borderRadius: 1 }}
            onClick={() => {
              summary.current?.focus();
              onDiscard(ticket);
            }}><TrashIcon /></IconButton>
        </Stack>}
      />)}
    </Stack>}
  </DialogFrame>;
}
