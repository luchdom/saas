import { isPeopleRecord, isPersonId, parseClientChoice, parseStaffChoice } from './people-contracts';
import { tipPresets, type ParkedSale, type SaleLine, type SaleRegister, type SaleRequest, type SaleTicket, type TipMode } from './sale-draft-contracts';

function integer(value: unknown, minimum = 0): value is number {
  return typeof value === 'number' && Number.isSafeInteger(value) && value >= minimum;
}

function amount(value: unknown): value is number {
  return typeof value === 'number' && Number.isFinite(value) && value >= 0;
}

function tipMode(value: unknown): value is TipMode {
  return value === 'none' || value === 'amount' || value === 'percent';
}

function validTip(mode: TipMode, value: number) {
  if (mode === 'percent') return tipPresets.some(preset => preset === value);
  if (mode === 'none') return value === 0;
  return value <= 1_000_000 && Number(value.toFixed(2)) === value;
}

export function parseSaleRequest(value: unknown): SaleRequest | null {
  if (!isPeopleRecord(value) || !isPersonId(value.commandId) || !integer(value.expectedVersion)) return null;
  const { commandId, expectedVersion, kind, catalogItemId, lineId, customerId, staffId, parkedTicketId, delta, tipMode: mode, tipValue } = value;
  const common = { commandId, expectedVersion };
  switch (kind) {
    case 'AddItem':
      return isPersonId(catalogItemId) ? { ...common, kind, catalogItemId } : null;
    case 'ChangeQuantity':
      return isPersonId(lineId) && (delta === 1 || delta === -1) ? { ...common, kind, lineId, delta } : null;
    case 'RemoveLine':
      return isPersonId(lineId) ? { ...common, kind, lineId } : null;
    case 'SetCustomer':
      return customerId === null || isPersonId(customerId) ? { ...common, kind, customerId } : null;
    case 'SetProvider':
      return isPersonId(lineId) && (staffId === null || isPersonId(staffId)) ? { ...common, kind, lineId, staffId } : null;
    case 'SetTipRecipient':
      return staffId === null || isPersonId(staffId) ? { ...common, kind, staffId } : null;
    case 'SetTip':
      return tipMode(mode) && amount(tipValue) && validTip(mode, tipValue) ? { ...common, kind, tipMode: mode, tipValue } : null;
    case 'Resume':
    case 'Discard':
      return isPersonId(parkedTicketId) ? { ...common, kind, parkedTicketId } : null;
    case 'Clear':
    case 'Park':
    case 'ReviewTotals':
      return { ...common, kind };
    default:
      return null;
  }
}

function parseLine(value: unknown): SaleLine | null {
  if (!isPeopleRecord(value)) return null;
  const { id, catalogItemId, type, name, quantity, unitPrice, subtotal, tax, total, available } = value;
  const provider = value.provider == null ? null : parseStaffChoice(value.provider);
  if (!isPersonId(id) || !isPersonId(catalogItemId) || (type !== 'Product' && type !== 'Service') ||
      typeof name !== 'string' || !name || !integer(quantity, 1) || !amount(unitPrice) ||
      !amount(subtotal) || !amount(tax) || !amount(total) || typeof available !== 'boolean' ||
      (value.provider != null && !provider)) return null;
  return { id, catalogItemId, type, name, quantity, unitPrice, subtotal, tax, total, provider, available };
}

function parseTicket(value: unknown): SaleTicket | null {
  if (!isPeopleRecord(value)) return null;
  const { id, subtotal, tax, total, pricesIncludeTax, pricingChanged } = value;
  const customer = value.customer == null ? null : parseClientChoice(value.customer);
  if (!isPersonId(id) || !amount(subtotal) || !amount(tax) || !amount(total) || typeof pricesIncludeTax !== 'boolean' ||
      typeof pricingChanged !== 'boolean' || !Array.isArray(value.lines) || !isPeopleRecord(value.tip) ||
      (value.customer != null && !customer)) return null;
  const lines = value.lines.map(parseLine);
  if (lines.some(line => line === null)) return null;
  const { mode, value: tipValue, amount: tipAmount } = value.tip;
  const recipient = value.tip.recipient == null ? null : parseStaffChoice(value.tip.recipient);
  if (!tipMode(mode) || !amount(tipValue) || !validTip(mode, tipValue) || !amount(tipAmount) ||
      (value.tip.recipient != null && !recipient)) return null;
  return { id, customer, lines: lines.filter(line => line !== null), tip: { mode, value: tipValue, amount: tipAmount, recipient },
    subtotal, tax, total, pricesIncludeTax, pricingChanged };
}

function parseParked(value: unknown): ParkedSale | null {
  if (!isPeopleRecord(value)) return null;
  const { id, ticketNumber, parkedAtUtc, unitCount, total, itemNames } = value;
  const customerName = value.customerName ?? null;
  if (!isPersonId(id) || !integer(ticketNumber, 1) || typeof parkedAtUtc !== 'string' ||
      !Number.isFinite(Date.parse(parkedAtUtc)) || (customerName !== null && typeof customerName !== 'string') ||
      !integer(unitCount, 1) || !amount(total) || !Array.isArray(itemNames) ||
      !itemNames.every((name): name is string => typeof name === 'string' && !!name)) return null;
  return { id, ticketNumber, parkedAtUtc, customerName, unitCount, total, itemNames };
}

export function parseSaleRegister(value: unknown): (SaleRegister & { appliedVersion?: number }) | null {
  if (!isPeopleRecord(value) || !integer(value.version) || !Array.isArray(value.parked)) return null;
  const active = value.active == null ? null : parseTicket(value.active);
  if (value.active != null && !active) return null;
  const parked = value.parked.map(parseParked);
  if (parked.some(ticket => ticket === null)) return null;
  const appliedVersion = value.appliedVersion ?? undefined;
  if (appliedVersion !== undefined && (!integer(appliedVersion, 1) || appliedVersion > value.version)) return null;
  return { version: value.version, active, parked: parked.filter(ticket => ticket !== null),
    peopleDetached: value.peopleDetached === true, appliedVersion };
}
