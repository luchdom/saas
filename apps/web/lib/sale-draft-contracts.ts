import type { ClientChoice, StaffChoice } from './people-contracts';

// 200 active rows and 100 parked cards with three names each fit even with UTF-16 JSON escapes.
export const SALE_RESPONSE_LIMIT = 2 * 1024 * 1024;

export const tipPresets = [15, 18, 20, 25] as const;
export type TipMode = 'none' | 'percent' | 'amount';

export type SaleLine = {
  id: string;
  catalogItemId: string;
  type: 'Product' | 'Service';
  name: string;
  quantity: number;
  unitPrice: number;
  subtotal: number;
  tax: number;
  total: number;
  provider: StaffChoice | null;
  available: boolean;
};

export type SaleTicket = {
  id: string;
  customer: ClientChoice | null;
  lines: SaleLine[];
  tip: { mode: TipMode; value: number; amount: number; recipient: StaffChoice | null };
  subtotal: number;
  tax: number;
  total: number;
  pricesIncludeTax: boolean;
  pricingChanged: boolean;
};

export type ParkedSale = {
  id: string;
  ticketNumber: number;
  parkedAtUtc: string;
  customerName: string | null;
  unitCount: number;
  total: number;
  itemNames: string[];
};

export type SaleRegister = {
  version: number;
  active: SaleTicket | null;
  parked: ParkedSale[];
  peopleDetached?: boolean;
};

export type SaleTarget = { ticketId: string | null; version?: number };

export function matchesSaleTarget(register: SaleRegister | null, target: SaleTarget) {
  return register !== null && (register.active?.id ?? null) === target.ticketId &&
    (target.version === undefined || register.version === target.version);
}

export type SaleCommand =
  | { kind: 'AddItem'; catalogItemId: string }
  | { kind: 'ChangeQuantity'; lineId: string; delta: -1 | 1 }
  | { kind: 'RemoveLine'; lineId: string }
  | { kind: 'SetCustomer'; customerId: string | null }
  | { kind: 'SetProvider'; lineId: string; staffId: string | null }
  | { kind: 'SetTip'; tipMode: TipMode; tipValue: number }
  | { kind: 'SetTipRecipient'; staffId: string | null }
  | { kind: 'Clear' | 'Park' | 'ReviewTotals' }
  | { kind: 'Resume' | 'Discard'; parkedTicketId: string };

export type SaleRequest = SaleCommand & { commandId: string; expectedVersion: number };
export type SaleContext = { tenantId: string; scope: string; registerId: string | null };
export type SaleFailure = { outcome: 'forbidden' | 'unconfigured' | 'missing' | 'conflict' | 'invalid' | 'parked-limit' | 'retry' };
export type SaleRead = { outcome: 'accepted'; value: SaleRegister } | SaleFailure;
export type SaleWrite = { outcome: 'accepted'; value: SaleRegister; appliedVersion: number } | SaleFailure;

const brl = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });

export function saleMoney(amount: number) {
  return brl.format(amount);
}

export function saleUnits(ticket: SaleTicket | null) {
  return ticket?.lines.reduce((units, line) => units + line.quantity, 0) ?? 0;
}

export function tipPreview(ticket: SaleTicket, percent: number) {
  const services = ticket.lines.reduce((cents, line) => line.type === 'Service'
    ? cents + Math.round(line.subtotal * 100) : cents, 0);
  const base = services || Math.round(ticket.subtotal * 100);
  return Math.round(base * percent / 100) / 100;
}
