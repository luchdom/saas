export type ManagedType = 'Product' | 'Service';

export const catalogIconNames = {
  product: 'Product',
  gift: 'Gift',
  service: 'Service',
  bottle: 'Bottle',
  brush: 'Brush',
  sparkles: 'Sparkles',
  scissors: 'Scissors'
} as const;

export const catalogTileColors = {
  '#e0f2fe': 'Sky',
  '#fce7f3': 'Pink',
  '#fef3c7': 'Amber',
  '#dbeafe': 'Blue',
  '#dcfce7': 'Mint',
  '#ede9fe': 'Violet',
  '#e2e8f0': 'Gray',
  '#f3e8ff': 'Lilac',
  '#fee2e2': 'Rose',
  '#fbbf24': 'Gold'
} as const;

export type CatalogIconKey = keyof typeof catalogIconNames;
export type CatalogTileColor = keyof typeof catalogTileColors;

export function isCatalogIcon(value: unknown): value is CatalogIconKey {
  return typeof value === 'string' && Object.hasOwn(catalogIconNames, value);
}

export function isCatalogTileColor(value: unknown): value is CatalogTileColor {
  return typeof value === 'string' && Object.hasOwn(catalogTileColors, value);
}

export interface PosShop {
  locationId: string;
  locationName: string;
  registerId: string;
  registerName: string;
  pricesIncludeTax: boolean;
}

export interface TaxRate {
  id: string;
  name: string;
  rate: number;
}

export interface ManagedItem {
  id: string;
  type: ManagedType;
  name: string;
  price: number | null;
  payablePrice: number | null;
  taxRateId: string | null;
  brand: string | null;
  stockQuantity: number | null;
  durationMinutes: number | null;
  icon: CatalogIconKey | null;
  tileColor: CatalogTileColor | null;
  version: number;
}

export type ManagedPage = { items: ManagedItem[]; pagination: { page: number; pageSize: number; totalCount: number } };
export type ManagedQuery = { type: ManagedType; page: number; search: string };

export type ItemInput = Pick<ManagedItem, 'type' | 'name' | 'brand' | 'stockQuantity' | 'durationMinutes' | 'icon' | 'tileColor'> & {
  price: number;
  taxRateId: string;
};

export type ItemWrite = { requestId: string } | { id: string; expectedVersion: number };

export type WriteResult<T> =
  | { outcome: 'accepted'; value: T }
  | { outcome: 'invalid'; fields: Record<string, string> }
  | { outcome: 'forbidden' | 'conflict' | 'retry' };

export type ManagementPageResult = { outcome: 'accepted'; value: ManagedPage } | { outcome: 'forbidden' | 'retry' };

export const MANAGEMENT_PAGE_SIZE = 24;
export const MAXIMUM_CATALOG_PRICE = 1_000_000;

export function isRecord(value: unknown): value is Record<string, unknown> {
  return value !== null && typeof value === 'object' && !Array.isArray(value);
}

export function isCatalogId(value: unknown): value is string {
  return typeof value === 'string' && /^[a-f0-9]{8}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{4}-[a-f0-9]{12}$/i.test(value);
}

export function isVersion(value: unknown): value is number {
  return typeof value === 'number' && Number.isSafeInteger(value) && value > 0;
}

export function isManagedType(value: unknown): value is ManagedType {
  return value === 'Product' || value === 'Service';
}

function isText(value: unknown, max: number): value is string {
  return typeof value === 'string' && !!value.trim() && value.length <= max;
}

function isNumber(value: unknown, min: number, max: number): value is number {
  return typeof value === 'number' && Number.isFinite(value) && value >= min && value <= max;
}

export function parsePosShop(value: unknown): PosShop | null {
  if (!isRecord(value)) return null;
  const { locationId, locationName, registerId, registerName, pricesIncludeTax } = value;
  if (!isCatalogId(locationId) || !isCatalogId(registerId) || !isText(locationName, 200) ||
    !isText(registerName, 200) || typeof pricesIncludeTax !== 'boolean') return null;
  return { locationId, locationName, registerId, registerName, pricesIncludeTax };
}

export function parseTaxRate(value: unknown): TaxRate | null {
  if (!isRecord(value)) return null;
  const { id, name, rate } = value;
  return isCatalogId(id) && isText(name, 80) && isNumber(rate, 0, 100) ? { id, name, rate } : null;
}

export function parseManagedItem(value: unknown): ManagedItem | null {
  if (!isRecord(value)) return null;
  const { id, type, name, price, payablePrice, taxRateId, brand, stockQuantity, durationMinutes, icon, tileColor, version } = value;
  if (!isCatalogId(id) || !isManagedType(type) || !isText(name, 160) || !isVersion(version) ||
    (price !== null && !isNumber(price, 0, MAXIMUM_CATALOG_PRICE)) ||
    (payablePrice !== null && !isNumber(payablePrice, 0, MAXIMUM_CATALOG_PRICE)) ||
    (taxRateId !== null && !isCatalogId(taxRateId)) ||
    (brand != null && !isText(brand, 500)) ||
    (stockQuantity != null && (!isNumber(stockQuantity, 0, 2_147_483_647) || !Number.isInteger(stockQuantity))) ||
    (durationMinutes != null && (!isNumber(durationMinutes, 0, 2_147_483_647) || !Number.isInteger(durationMinutes)))) return null;
  return { id, type, name, price, payablePrice, taxRateId, brand: brand ?? null, stockQuantity: stockQuantity ?? null,
    durationMinutes: durationMinutes ?? null, icon: isCatalogIcon(icon) ? icon : null,
    tileColor: isCatalogTileColor(tileColor) ? tileColor : null, version };
}

export function parseManagedPage(value: unknown): ManagedPage | null {
  if (!isRecord(value) || !Array.isArray(value.items) || value.items.length > MANAGEMENT_PAGE_SIZE || !isRecord(value.pagination)) return null;
  const { page, pageSize, totalCount } = value.pagination;
  if (!isNumber(page, 1, 10_000) || !Number.isInteger(page) || pageSize !== MANAGEMENT_PAGE_SIZE ||
    !isNumber(totalCount, 0, Number.MAX_SAFE_INTEGER) || !Number.isInteger(totalCount)) return null;
  const items = value.items.map(parseManagedItem);
  if (items.some(item => item === null)) return null;
  return { items: items as ManagedItem[], pagination: { page, pageSize, totalCount } };
}

export function parseDecimalInput(value: string, scale: 2 | 4, max: number): number | null {
  const match = /^\d{1,7}(?:[.,](\d{1,4}))?$/.exec(value.trim());
  if (!match || (match[1]?.length ?? 0) > scale) return null;
  const amount = Number(value.replace(',', '.'));
  return isNumber(amount, 0, max) ? amount : null;
}

export function pricingModeText(pricesIncludeTax: boolean): string {
  return pricesIncludeTax ? 'Tax included in price' : 'Tax added to price';
}

export const formatBrl = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format;
