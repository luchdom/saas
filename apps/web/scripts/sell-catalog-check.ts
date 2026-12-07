import { readFileSync } from 'node:fs';
// @ts-ignore Node's type-stripping runtime requires explicit TypeScript extensions.
import { applyBackendHeaderOptions } from '../lib/backend-header-options.ts';
// @ts-ignore Node's type-stripping runtime requires explicit TypeScript extensions.
import { CATALOG_RESPONSE_LIMIT, cancelCatalogResponse, readBoundedCatalogJson } from '../lib/catalog-transport.ts';
// @ts-ignore Node's type-stripping runtime requires explicit TypeScript extensions.
import { CatalogQueryLifecycle } from '../lib/catalog-query-lifecycle.ts';
// @ts-ignore Node's type-stripping runtime requires explicit TypeScript extensions.
import { catalogEntryInteraction } from '../lib/catalog-interaction-state.ts';
// @ts-ignore Node's type-stripping runtime requires explicit TypeScript extensions.
import { catalogPageRange, createCatalogIntent, createCustomIntent, forbiddenCatalogPresentation, intentLabel, parseCatalogAmount, parseCatalogPage, resolveCatalogView } from '../lib/catalog-contracts.ts';
// @ts-ignore Node's type-stripping runtime requires explicit TypeScript extensions.
import { parseDecimalInput, parseManagedItem, parsePosShop } from '../lib/catalog-management-contracts.ts';

function ok(value: unknown, message: string): asserts value { if (!value) throw new Error(message); }

const catalogGetOptions = { includeContentType: false, accept: 'application/json' } as const;
ok(applyBackendHeaderOptions({}, {})['Content-Type'] === 'application/json', 'Default backend JSON request headers regressed.');
const catalogGetHeaders = applyBackendHeaderOptions({
  'Content-Type': 'application/json', Accept: 'text/plain', Authorization: 'Bearer catalog-check-token',
  'X-Debug-User-Id': 'catalog-check-admin', 'X-Debug-Platform-Role': 'Admin',
  'X-Assisted-Access-Session': '11200000-0000-4000-8000-000000000002', 'X-Tenant-Id': '11200000-0000-4000-8000-000000000003'
}, catalogGetOptions);
ok(catalogGetHeaders.Accept === 'application/json' && !('Content-Type' in catalogGetHeaders)
  && catalogGetHeaders.Authorization === 'Bearer catalog-check-token'
  && catalogGetHeaders['X-Debug-User-Id'] === 'catalog-check-admin'
  && catalogGetHeaders['X-Debug-Platform-Role'] === 'Admin'
  && catalogGetHeaders['X-Assisted-Access-Session'] === '11200000-0000-4000-8000-000000000002'
  && catalogGetHeaders['X-Tenant-Id'] === '11200000-0000-4000-8000-000000000003', 'Catalog GET headers lost authority or retained Content-Type.');

const item = { id: '11200000-0000-0000-0000-000000000001', type: 'Product', name: 'Catalog check item', description: null, displayAmount: 12.5, currency: 'BRL', imageUrl: null, metadata: 'Low stock', isAvailable: true } as const;
const page = { items: [item], pagination: { page: 1, pageSize: 24, totalCount: 1, hasNextPage: false }, defaultView: 'grid' };

ok(parseCatalogPage(page)?.items[0]?.name === 'Catalog check item', 'Catalog response contract was not parsed.');
ok(parseCatalogPage({ ...page, items: [{ ...item, displayAmount: 110, icon: 'gift', tileColor: '#fce7f3' }] })?.items[0]?.displayAmount === 110,
  'Sell must keep the server quote rather than recalculating tax in the browser.');
const editable = { id: item.id, type: 'Product', name: item.name, price: 100, payablePrice: 110, taxRateId: item.id,
  brand: null, stockQuantity: 0, durationMinutes: null, icon: 'gift', tileColor: '#fce7f3', version: 1 };
ok(parseManagedItem(editable)?.price === 100 && parseManagedItem(editable)?.payablePrice === 110 &&
  parseManagedItem({ ...editable, version: 0 }) === null, 'Management needs separate prices and an edit version.');
ok(parseManagedItem({ ...editable, price: null, payablePrice: null, taxRateId: null }) !== null,
  'A legacy item must be repairable in Catalog.');
ok(parseDecimalInput('0', 2, 1000000) === 0 && parseDecimalInput('100,05', 2, 1000000) === 100.05 &&
  parseDecimalInput('1.005', 2, 1000000) === null && parseDecimalInput('1,0005', 4, 100) === 1.0005 &&
  parseDecimalInput('1e2', 2, 1000000) === null, 'Decimal inputs did not preserve the price/rate precision policy.');
const shop = { locationId: item.id, registerId: item.id, locationName: 'Test location', registerName: 'Test register', pricesIncludeTax: false };
ok(parsePosShop(shop)?.registerName === 'Test register' && parsePosShop({ ...shop, pricesIncludeTax: 'false' }) === null,
  'Sell must use a server-validated register and pricing context.');
ok(parseCatalogPage({ ...page, defaultView: 'invalid' }) === null, 'Invalid catalog view was accepted from the server.');
ok(resolveCatalogView('list', 'grid') === 'list' && resolveCatalogView('invalid', 'list') === 'list', 'Device view validation is unsafe.');
ok(parseCatalogAmount('12.50') === '12.50' && parseCatalogAmount('12,5') === '12.5', 'Valid decimal amounts were rejected.');
for (const invalid of ['', '0', '-2', '1.234', '1,2.3', '1000000.01', ' 12.50 ', '01.00']) ok(parseCatalogAmount(invalid) === null, `Invalid amount was accepted: ${invalid}`);
ok(parseCatalogPage({ ...page, items: [{ ...item, imageUrl: `https://example.test/${'x'.repeat(2027)}` }] }) !== null, 'The legal 2048-character image URL was rejected.');
ok(parseCatalogPage({ ...page, items: [{ ...item, imageUrl: `https://example.test/${'x'.repeat(2028)}` }] }) === null, 'An over-limit image URL was accepted.');
for (const invalidItem of [
  { ...item, name: '' }, { ...item, name: ' name' }, { ...item, name: 'n'.repeat(161) },
  { ...item, currency: 'brl' }, { ...item, currency: 'BR' }, { ...item, currency: 'BRLL' },
  { ...item, description: '' }, { ...item, description: ' description' }, { ...item, description: 'd'.repeat(1001) },
  { ...item, imageUrl: '' }, { ...item, imageUrl: ' image' }, { ...item, metadata: '' }, { ...item, metadata: ' metadata' }, { ...item, metadata: 'm'.repeat(501) }
]) ok(parseCatalogPage({ ...page, items: [invalidItem] }) === null, 'Required/optional catalog field invariant failed closed.');
ok(parseCatalogPage({ ...page, items: [{ ...item, name: 'n'.repeat(160), description: 'd'.repeat(1000), imageUrl: `https://example.test/${'i'.repeat(2027)}`, metadata: 'm'.repeat(500), currency: 'BRL' }] }) !== null, 'Maximum legal catalog fields were rejected.');

const largestPage = { ...page, items: Array.from({ length: 24 }, (_, index) => ({ ...item, id: `11200000-0000-0000-0000-${String(index + 1).padStart(12, '0')}`, name: `Item ${index}`, description: 'd'.repeat(1000), imageUrl: `https://example.test/${'i'.repeat(2027)}`, metadata: 'm'.repeat(500) })), pagination: { page: 1, pageSize: 24, totalCount: 24, hasNextPage: false } };
const largestBytes = new TextEncoder().encode(JSON.stringify(largestPage));
ok(largestBytes.byteLength < CATALOG_RESPONSE_LIMIT, 'The catalog transport cap is below the maximum legal page.');
ok(parseCatalogPage(largestPage)?.items.length === 24, 'The maximum legal catalog page was rejected.');

function responseFor(bytes: Uint8Array, contentLength?: number) {
  let offset = 0; let cancelled = false;
  const body = { getReader: () => ({ read: async () => offset >= bytes.length ? { done: true, value: undefined } : { done: false, value: bytes.slice(offset, offset = bytes.length) }, cancel: async () => { cancelled = true; } }), cancel: async () => { cancelled = true; } };
  return { response: { headers: new Headers(contentLength === undefined ? {} : { 'content-length': String(contentLength) }), body } as unknown as Response, cancelled: () => cancelled };
}

const legalResponse = responseFor(largestBytes);
ok((await readBoundedCatalogJson(legalResponse.response) as { items?: unknown[] }).items?.length === 24, 'Maximum legal transport body was rejected.');
const tooLarge = responseFor(new Uint8Array(CATALOG_RESPONSE_LIMIT + 1), CATALOG_RESPONSE_LIMIT + 1);
await readBoundedCatalogJson(tooLarge.response).then(() => { throw new Error('Over-limit response was accepted.'); }, () => undefined);
ok(tooLarge.cancelled(), 'Over-limit response was not cancelled.');
const cancelled = responseFor(new Uint8Array()); await cancelCatalogResponse(cancelled.response); ok(cancelled.cancelled(), 'Non-success response cancellation contract is missing.');

const lifecycle = new CatalogQueryLifecycle({ type: 'Product', search: '', page: 1, pageSize: 24 });
const pendingSearch = lifecycle.schedule('coffee'); lifecycle.immediate({ type: 'Service', search: 'coffee', page: 1, pageSize: 24 }); ok(lifecycle.consume(pendingSearch) === null, 'A stale search debounce can undo a category change.');
const pendingPage = lifecycle.schedule('coffee'); lifecycle.immediate({ type: 'Service', search: 'coffee', page: 2, pageSize: 24 }); ok(lifecycle.consume(pendingPage) === null, 'A stale search debounce can undo pagination.');
const pendingClear = lifecycle.schedule('coffee'); lifecycle.immediate({ type: 'Service', search: '', page: 1, pageSize: 24 }); ok(lifecycle.consume(pendingClear) === null, 'A stale search debounce can undo clear-search.');
ok(catalogEntryInteraction('ready', true).canActivate && !catalogEntryInteraction('ready', true).disabled, 'A settled available entry is not actionable.');
for (const refresh of ['tab', 'search', 'page'] as const) {
  const retained = catalogEntryInteraction('loading', true);
  ok(retained.disabled && !retained.canActivate, `A retained ${refresh} refresh entry is enabled but cannot activate.`);
}
ok(catalogEntryInteraction('ready', false).disabled && !catalogEntryInteraction('forbidden', true).canActivate, 'Unavailable or unauthorized entries can activate.');

const catalogIntent = createCatalogIntent(item); const customIntent = createCustomIntent('custom-item', 'Hem adjustment', '12.50');
ok(catalogIntent.kind === 'catalog' && catalogIntent.catalogItemId === item.id && catalogIntent.itemType === 'Product' && catalogIntent.displayAmount === '12.50', 'Catalog intent loses safe identity/presentation fields.');
ok(customIntent.kind === 'custom-item' && customIntent.name === 'Hem adjustment' && customIntent.decimalAmount === '12.50' && intentLabel(customIntent) === 'Custom item', 'Custom intent loses normalized values.');
ok(catalogPageRange({ ...page, pagination: { page: 2, pageSize: 24, totalCount: 25, hasNextPage: false } }).start === 25, 'Paging context is incorrect.');
const zeroRange = catalogPageRange({ ...page, pagination: { page: 1, pageSize: 24, totalCount: 0, hasNextPage: false } });
const partialRange = catalogPageRange({ ...page, pagination: { page: 2, pageSize: 24, totalCount: 25, hasNextPage: false } });
const exactRange = catalogPageRange({ ...page, pagination: { page: 2, pageSize: 24, totalCount: 48, hasNextPage: false } });
const shrunkRange = catalogPageRange({ ...page, pagination: { page: 3, pageSize: 24, totalCount: 25, hasNextPage: false } });
ok(zeroRange.start === 0 && zeroRange.end === 0 && partialRange.start === 25 && partialRange.end === 25 && exactRange.start === 25 && exactRange.end === 48 && shrunkRange.start === 0 && shrunkRange.end === 0, 'Zero/last/out-of-range pagination context is incoherent.');
const acceptedPresentation = { catalog: page, intent: catalogIntent, announcement: '1 catalog item found.' }; const forbiddenPresentation = forbiddenCatalogPresentation();
ok(acceptedPresentation.catalog.items[0].name === 'Catalog check item' && forbiddenPresentation.catalog === null && forbiddenPresentation.intent === null && forbiddenPresentation.announcement === '', 'Accepted-to-forbidden masking can disclose a prior catalog name, count, page, or intent.');

const component = readFileSync('./components/sell-catalog.tsx', 'utf8'); const styles = readFileSync('./components/sell-catalog.module.css', 'utf8'); const server = readFileSync('./lib/catalog.ts', 'utf8'); const action = readFileSync('./app/dashboard/sell-actions.ts', 'utf8'); const dashboard = readFileSync('./app/dashboard/page.tsx', 'utf8');
for (const required of ['catalogEntryInteraction(status, item.isAvailable)', 'disabled={interaction.disabled}', 'data-refreshing={status === \'loading\' || undefined}', 'forbiddenCatalogPresentation()', "try { result = await loadCatalogAction(next, tenantId, workspaceScope); } catch { result = { outcome: 'retry' }; }", 'if (status !== \'ready\' || !catalog)', 'catalogReady && dialog ===', 'createCatalogIntent(item)', 'createCustomIntent(', "aria-busy={status === 'loading' || undefined}", 'Catalog results for', 'Register, unavailable', 'aria-label="Current Sale"', 'key={scope}', 'range.start === 0 && range.total > 0']) ok(`${component}\n${dashboard}`.includes(required), `Sell safety/accessibility contract is missing: ${required}`);
ok(!component.includes('fetch(') && !component.includes('setSale') && !component.includes('localStorage.setItem(VIEW_STORAGE_KEY, intent'), 'Client intent crossed its memory-only boundary.');
const selectionStatus = component.match(/<p className=\{styles\.liveRegion\} role="status">([\s\S]*?)<\/p>/)?.[1];
ok(selectionStatus?.includes('intent.name'), 'The current sale selection needs an announcement outside the ticket drawer.');
ok(styles.includes(".entry[data-available='true']:not(:disabled):hover"), 'Disabled retained catalog entries can still receive interactive hover styling.');
ok(server.includes('await cancelCatalogResponse(response);') && action.includes('resolveWorkspace(session)') && !action.includes('tenantId:'), 'Server authority or response cleanup is missing.');
const priceRead = action.indexOf('await loadCatalogPage(workspace.session');
const sessionCheck = action.indexOf('await getWorkspaceScope(session, session.userId) !== expectedScope');
ok(sessionCheck >= 0 && sessionCheck < action.indexOf('await resolveWorkspace(session)') &&
  priceRead > sessionCheck && action.includes('workspace.session.tenantId !== expectedTenantId') &&
  action.includes("error.kind === 'terminal'"), 'Sell must check the session before reading shop data and mask rejected workspaces.');
ok(server.includes("createBackendHeaders(session, true, { includeContentType: false, accept: 'application/json' })") && readFileSync('./lib/backend.ts', 'utf8').includes('applyBackendHeaderOptions({}, options)'), 'Catalog GET is not pinned to its bodyless header contract.');
