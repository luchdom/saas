export type CatalogItemType = 'Product' | 'Service' | 'Contract' | 'GiftCard';
export type CatalogView = 'grid' | 'list';

export interface CatalogItem {
  id: string;
  type: CatalogItemType;
  name: string;
  description: string | null;
  displayAmount: number | null;
  currency: string;
  imageUrl: string | null;
  metadata: string | null;
  isAvailable: boolean;
  icon?: string;
  tileColor?: string;
}

export interface CatalogPage {
  items: CatalogItem[];
  pagination: { page: number; pageSize: number; totalCount: number; hasNextPage: boolean };
  defaultView: CatalogView;
}

export interface CatalogQuery {
  type: CatalogItemType;
  search: string;
  page: number;
  pageSize: 24;
}

export type LoadCatalogResult =
  | { outcome: 'accepted'; data: CatalogPage }
  | { outcome: 'forbidden' | 'retry' };

/** Ephemeral, client-memory-only selection context. It is never a sale, cart, or mutation payload. */
export type TicketLineIntent =
  | { kind: 'catalog'; catalogItemId: string; itemType: CatalogItemType; name: string; displayAmount: string | null }
  | { kind: 'custom-item'; name: string; decimalAmount: string }
  | { kind: 'custom-gift-amount'; name: string; decimalAmount: string };

const CATALOG_ID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;
const CATALOG_TYPES: readonly CatalogItemType[] = ['Product', 'Service', 'Contract', 'GiftCard'];
const VIEWS: readonly CatalogView[] = ['grid', 'list'];
const AMOUNT = /^(?:0|[1-9]\d{0,6})(?:[.,]\d{1,2})?$/;
const CURRENCY = /^[A-Z]{3}$/;

function record(value: unknown): Record<string, unknown> | null {
  return value && typeof value === 'object' && !Array.isArray(value) ? value as Record<string, unknown> : null;
}

function boundedText(value: unknown, maximum: number, nullable = false): string | null {
  if (value === null && nullable) return null;
  return typeof value === 'string' && value.trim() === value && value.length > 0 && value.length <= maximum ? value : null;
}

function boundedNumber(value: unknown, minimum: number, maximum: number): number | null {
  return typeof value === 'number' && Number.isFinite(value) && value >= minimum && value <= maximum ? value : null;
}

export function isCatalogItemType(value: unknown): value is CatalogItemType {
  return typeof value === 'string' && CATALOG_TYPES.includes(value as CatalogItemType);
}

export function isCatalogView(value: unknown): value is CatalogView {
  return typeof value === 'string' && VIEWS.includes(value as CatalogView);
}

export function resolveCatalogView(storedValue: unknown, serverDefault: unknown): CatalogView {
  const fallback = isCatalogView(serverDefault) ? serverDefault : 'grid';
  return isCatalogView(storedValue) ? storedValue : fallback;
}

export function parseCatalogPage(value: unknown, expectedPageSize = 24): CatalogPage | null {
  const body = record(value);
  const pagination = record(body?.pagination);
  if (!body || !pagination || !Array.isArray(body.items) || !isCatalogView(body.defaultView)) return null;
  const page = boundedNumber(pagination.page, 1, 10_000);
  const pageSize = boundedNumber(pagination.pageSize, 1, 100);
  const totalCount = boundedNumber(pagination.totalCount, 0, 1_000_000);
  if (page === null || totalCount === null || !Number.isInteger(page) || pageSize !== expectedPageSize || !Number.isInteger(totalCount) || typeof pagination.hasNextPage !== 'boolean' || body.items.length > pageSize) return null;
  const items = body.items.map(value => {
    const item = record(value);
    const id = boundedText(item?.id, 36);
    const name = boundedText(item?.name, 160);
    const type = item?.type;
    const currency = boundedText(item?.currency, 3);
    const description = boundedText(item?.description, 1_000, true);
    const imageUrl = boundedText(item?.imageUrl, 2_048, true);
    const metadata = boundedText(item?.metadata, 500, true);
    const amount = item?.displayAmount === null ? null : boundedNumber(item?.displayAmount, 0, 1_000_000);
    if (!id || !CATALOG_ID.test(id) || !name || !isCatalogItemType(type) || !currency || !CURRENCY.test(currency) || (item?.description !== null && !description) || (item?.imageUrl !== null && !imageUrl) || (item?.metadata !== null && !metadata) || (item?.displayAmount !== null && amount === null) || typeof item?.isAvailable !== 'boolean') return null;
    return { id, type, name, description, displayAmount: amount, currency, imageUrl, metadata, isAvailable: item.isAvailable,
      icon: boundedText(item.icon, 16) ?? undefined, tileColor: boundedText(item.tileColor, 7) ?? undefined } satisfies CatalogItem;
  });
  return items.some(item => item === null) ? null : {
    items: items as CatalogItem[],
    pagination: { page, pageSize, totalCount, hasNextPage: pagination.hasNextPage },
    defaultView: body.defaultView
  };
}

export function parseCatalogAmount(value: string): string | null {
  const trimmed = value.trim();
  if (value !== trimmed || !AMOUNT.test(trimmed)) return null;
  const normalized = trimmed.replace(',', '.');
  const decimal = Number(normalized);
  return Number.isFinite(decimal) && decimal > 0 && decimal <= 1_000_000 ? normalized : null;
}

export function createCatalogIntent(item: CatalogItem): TicketLineIntent {
  return { kind: 'catalog', catalogItemId: item.id, itemType: item.type, name: item.name, displayAmount: item.displayAmount === null ? null : item.displayAmount.toFixed(2) };
}

export function createCustomIntent(kind: 'custom-item' | 'custom-gift-amount', name: string, decimalAmount: string): TicketLineIntent {
  return { kind, name, decimalAmount };
}

export function intentLabel(intent: TicketLineIntent): string {
  return intent.kind === 'catalog' ? intent.name : intent.kind === 'custom-item' ? 'Custom item' : 'Custom gift amount';
}

export function catalogPageRange(page: Pick<CatalogPage, 'pagination'> | null): { start: number; end: number; total: number } {
  if (!page || page.pagination.totalCount === 0) return { start: 0, end: 0, total: 0 };
  const start = (page.pagination.page - 1) * page.pagination.pageSize + 1;
  if (start > page.pagination.totalCount) return { start: 0, end: 0, total: page.pagination.totalCount };
  return { start, end: Math.min(page.pagination.totalCount, start + page.pagination.pageSize - 1), total: page.pagination.totalCount };
}

/** The only allowed presentation after an authorization loss: no prior catalog fact remains. */
export function forbiddenCatalogPresentation(): { catalog: null; intent: null; announcement: '' } {
  return { catalog: null, intent: null, announcement: '' };
}
