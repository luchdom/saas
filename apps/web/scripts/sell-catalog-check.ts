import { readFileSync } from 'node:fs';
// @ts-ignore Node's type-stripping runtime requires explicit TypeScript extensions.
import { matchesSaleTarget, SALE_RESPONSE_LIMIT, tipPreview, type SaleRegister } from '../lib/sale-draft-contracts.ts';
// @ts-ignore Node's type-stripping runtime requires explicit TypeScript extensions.
import { applyBackendHeaderOptions } from '../lib/backend-header-options.ts';
// @ts-ignore Node's type-stripping runtime requires explicit TypeScript extensions.
import { CATALOG_RESPONSE_LIMIT, cancelCatalogResponse, readBoundedCatalogJson } from '../lib/catalog-transport.ts';
// @ts-ignore Node's type-stripping runtime requires explicit TypeScript extensions.
import { CatalogQueryLifecycle } from '../lib/catalog-query-lifecycle.ts';
// @ts-ignore Node's type-stripping runtime requires explicit TypeScript extensions.
import { catalogEntryInteraction } from '../lib/catalog-interaction-state.ts';
// @ts-ignore Node's type-stripping runtime requires explicit TypeScript extensions.
import { catalogPageRange, forbiddenCatalogPresentation, isLowStockMetadata, parseCatalogPage, resolveCatalogView } from '../lib/catalog-contracts.ts';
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

ok(catalogPageRange({ ...page, pagination: { page: 2, pageSize: 24, totalCount: 25, hasNextPage: false } }).start === 25, 'Paging context is incorrect.');
const zeroRange = catalogPageRange({ ...page, pagination: { page: 1, pageSize: 24, totalCount: 0, hasNextPage: false } });
const partialRange = catalogPageRange({ ...page, pagination: { page: 2, pageSize: 24, totalCount: 25, hasNextPage: false } });
const exactRange = catalogPageRange({ ...page, pagination: { page: 2, pageSize: 24, totalCount: 48, hasNextPage: false } });
const shrunkRange = catalogPageRange({ ...page, pagination: { page: 3, pageSize: 24, totalCount: 25, hasNextPage: false } });
ok(zeroRange.start === 0 && zeroRange.end === 0 && partialRange.start === 25 && partialRange.end === 25 && exactRange.start === 25 && exactRange.end === 48 && shrunkRange.start === 0 && shrunkRange.end === 0, 'Zero/last/out-of-range pagination context is incoherent.');
const acceptedPresentation = { catalog: page, announcement: '1 catalog item found.' }; const forbiddenPresentation = forbiddenCatalogPresentation();
ok(acceptedPresentation.catalog.items[0].name === 'Catalog check item' && forbiddenPresentation.catalog === null && forbiddenPresentation.announcement === '', 'Accepted-to-forbidden masking can disclose a prior catalog name, count, or page.');

const component = readFileSync('./components/sell-catalog.tsx', 'utf8'); const styles = readFileSync('./components/sell-catalog.module.css', 'utf8'); const server = readFileSync('./lib/catalog.ts', 'utf8'); const action = readFileSync('./app/(workspace)/sell/sell-actions.ts', 'utf8'); const dashboard = readFileSync('./app/(workspace)/sell/page.tsx', 'utf8');
const ticket = readFileSync('./components/current-sale.tsx', 'utf8');
for (const required of [
  'catalogEntryInteraction(status, item.isAvailable && supported)', 'disabled={interaction.disabled || !canAdd}',
  "data-refreshing={status === 'loading' || undefined}", 'forbiddenCatalogPresentation()',
  'await loadCatalogAction(next, tenantId, workspaceScope)', "if (status !== 'ready' || !catalog",
  "sale.submit({ kind: 'AddItem', catalogItemId: item.id })", "aria-busy={status === 'loading' || undefined}",
  'Catalog results for', 'Register, unavailable', 'aria-label="Current Sale"', 'shop?.registerId', 'range.start === 0 && range.total > 0'
]) ok(`${component}\n${ticket}\n${dashboard}`.includes(required), `Sell safety/accessibility contract is missing: ${required}`);
ok(!component.includes('fetch(') && !component.includes("localStorage.setItem(VIEW_STORAGE_KEY, active"),
  'Client sale data crossed the guarded server or device-preferences boundary.');
const selectionStatus = component.match(/<p className=\{styles\.liveRegion\} role="status">([\s\S]*?)<\/p>/)?.[1];
ok(selectionStatus?.includes('sale.announcement'), 'Saved sale changes need an announcement outside the ticket drawer.');
ok(styles.includes(".entry[data-available='true']:not(:disabled):hover"), 'Disabled retained catalog entries can still receive interactive hover styling.');
ok(server.includes('await cancelCatalogResponse(response);') && action.includes('resolveWorkspace(session)') && !action.includes('tenantId:'), 'Server authority or response cleanup is missing.');
const priceRead = action.indexOf('await loadCatalogPage(workspace.session');
const sessionCheck = action.indexOf('await getWorkspaceScope(session, session.userId) !== expectedScope');
ok(sessionCheck >= 0 && sessionCheck < action.indexOf('await resolveWorkspace(session)') &&
  priceRead > sessionCheck && action.includes('workspace.session.tenantId !== expectedTenantId') &&
  action.includes("error.kind === 'terminal'"), 'Sell must check the session before reading shop data and mask rejected workspaces.');
ok(server.includes("createBackendHeaders(session, true, { includeContentType: false, accept: 'application/json' })") && readFileSync('./lib/backend.ts', 'utf8').includes('applyBackendHeaderOptions({}, options)'), 'Catalog GET is not pinned to its bodyless header contract.');

const saleActions = readFileSync('./app/(workspace)/sell/sale-draft-actions.ts', 'utf8');
const saleClient = readFileSync('./components/use-saved-sale.ts', 'utf8');
ok(saleActions.indexOf('await requirePeopleWorkspace(') < saleActions.indexOf('await fetch(') &&
  saleActions.includes('shop.registerId !== context.registerId') && saleActions.includes("cache: 'no-store'"),
'Register requests need fresh authorization, the expected register and a non-cached result.');
ok(saleClient.includes('expectedVersion: previous.version') && saleClient.includes('job.request ??=') &&
  saleClient.includes('result.value.version > result.appliedVersion') && saleClient.includes('!matchesSaleTarget(previous, job.target)'),
'Sale queue must preserve exact replay identity and stop on overtaken or mismatched edits.');
const registerRead = saleClient.slice(saleClient.indexOf('const read = useCallback('), saleClient.indexOf('  useEffect('));
const denial = registerRead.indexOf("if (result.outcome === 'forbidden')");
const uncertainRead = registerRead.indexOf('if (accessCheckOnly) return;');
const adoptResult = registerRead.indexOf('current.current = result.value');
ok(registerRead.includes('const accessCheckOnly = uncertain.current') &&
  denial >= 0 && uncertainRead > denial && adoptResult > uncertainRead,
'A register read must act on a denied scope during an uncertain write without replacing that write’s register.');
ok(component.includes("const draftDenied = draftEnabled && sale.response?.outcome === 'forbidden'") &&
  component.includes("const status = draftDenied ? 'forbidden' : catalogStatus") &&
  component.includes("if (draftDenied && catalogStatus !== 'forbidden') loseAccess();"),
'A confirmed register denial must use the existing full Sell mask without masking intentional read-only contexts.');
const enqueue = saleClient.slice(saleClient.indexOf('  function submit('));
ok(enqueue.indexOf('!matchesSaleTarget(register, expected)') >= 0 &&
  enqueue.indexOf('!matchesSaleTarget(register, expected)') < enqueue.indexOf('queue.current.push(') &&
  saleClient.indexOf('!matchesSaleTarget(previous, job.target)') < saleClient.indexOf('job.request ??='),
'The latest register must match the presented target before enqueue and again before a command gets its version.');
ok(component.includes('matchesSaleTarget(register, editor.revision)') &&
  component.includes('version: register.version') && component.includes('}, target.revision);') &&
  component.includes('closeEditor(currentEditor), currentEditor.revision)') &&
  component.includes('}, displayedTicket);'),
'Sell must carry the editor revision and guard ticket-wide operations with the displayed ticket identity.');
ok(saleActions.includes("command?.kind === 'Park' && 'parked' in problem.errors") &&
  saleClient.includes('Resume or discard a parked sale before parking another.'),
'Park limit recovery uses a known validation key and local guidance.');

const name = '簽'.repeat(160);
const maximalSale: SaleRegister = {
  version: 1,
  active: {
    id: item.id, subtotal: 50, tax: 50, total: 110, pricingChanged: true, pricesIncludeTax: true,
    tip: { mode: 'percent', value: 20, amount: 10, recipient: null },
    customer: { id: item.id, fullName: name, email: null, tag: 'New', avatarColor: '#7c3aed' },
    lines: Array.from({ length: 200 }, () => ({
      id: item.id, catalogItemId: item.id, type: 'Service', name, unitPrice: 0.5, quantity: 1,
      subtotal: 0.25, tax: 0.25, total: 0.5, available: false,
      provider: { id: item.id, fullName: name, title: name, avatarColor: '#7c3aed' }
    }))
  },
  parked: Array.from({ length: 100 }, (_, index) => ({
    id: item.id, ticketNumber: index + 1, parkedAtUtc: '2026-12-07T20:00:00Z', customerName: name,
    unitCount: 6, total: 157.2, itemNames: ['簽', '藍', '紅'].map(character => character.repeat(160))
  }))
};
const escapedSale = JSON.stringify(maximalSale).replace(/[^\x00-\x7f]/g,
  value => `\\u${value.charCodeAt(0).toString(16).padStart(4, '0')}`);
const saleBytes = new TextEncoder().encode(escapedSale);
ok(saleBytes.byteLength < SALE_RESPONSE_LIMIT && saleBytes.byteLength > CATALOG_RESPONSE_LIMIT,
  'Worst-case escaped sale text needs the dedicated response limit.');
const { response: largeSaleResponse } = responseFor(saleBytes, saleBytes.byteLength);
ok((await readBoundedCatalogJson(largeSaleResponse, SALE_RESPONSE_LIMIT) as SaleRegister).parked.length === 100,
  'Sale transport failed to decode a maximal-size register.');
ok(maximalSale.active && tipPreview(maximalSale.active, 20) === 10,
  'Tip previews use the server net service subtotal, including temporarily unavailable quoted services.');

const ticketA = maximalSale.active;
const editorTarget = { ticketId: ticketA.id, version: maximalSale.version };
const ticketTarget = { ticketId: ticketA.id };
const revisedA: SaleRegister = { ...maximalSale, version: maximalSale.version + 1 };
const swappedB: SaleRegister = { ...revisedA, active: { ...ticketA, id: 'replacement-ticket' } };
const empty: SaleRegister = { ...maximalSale, active: null };
ok(matchesSaleTarget(maximalSale, editorTarget) && !matchesSaleTarget(revisedA, editorTarget) &&
  !matchesSaleTarget(swappedB, editorTarget),
  'An editor opened on A cannot edit a new revision of A or any revision of B.');
ok(matchesSaleTarget(revisedA, ticketTarget) && !matchesSaleTarget(swappedB, ticketTarget),
  'Ticket-wide actions can drain pending edits on A but cannot retarget to B.');
ok(matchesSaleTarget(empty, { ticketId: null, version: empty.version }) &&
  !matchesSaleTarget(swappedB, { ticketId: null, version: empty.version }),
  'A customer editor opened on an empty register cannot edit a newly active ticket.');

ok(isLowStockMetadata('Low stock') && isLowStockMetadata(' low stock '),
  'Low-stock catalog metadata must get the warning treatment.');
ok(!isLowStockMetadata('8 in stock') && !isLowStockMetadata('30 min') && !isLowStockMetadata(null) && !isLowStockMetadata('Not low stock'),
  'Ordinary catalog metadata must not look like a stock warning.');
ok(component.includes('data-low-stock={(supported && item.isAvailable && isLowStockMetadata(item.metadata)) || undefined}'),
  'Only supported, available catalog cards may show the low-stock warning.');
ok(ticket.includes('line.available && isLowStockMetadata(item?.metadata) ? <span className={styles.lowStock}>'),
  'Available ticket rows must wrap low-stock metadata in the warning style.');
ok(/\.metadata\[data-low-stock='true'\], \.lowStock \{[^}]*--aura-warning/.test(styles), 'Low stock must use the warning token.');
const tabRules = styles.match(/\.tabs \{[^}]*\}/)?.[0] ?? '';
ok(tabRules.includes('scrollbar-width: none') && styles.includes('.tabs::-webkit-scrollbar { display: none; }'),
  'Category tabs must hide the native scrollbar.');
for (const edge of ["[data-overflow-end='true']", "[data-overflow-start='true']", "[data-overflow-start='true'][data-overflow-end='true']"]) {
  ok(new RegExp(`\\.tabs${edge.replace(/[[\]']/g, character => `\\${character}`)} \\{[^}]*mask-image`).test(styles),
    `Category tabs must fade the clipped edge for ${edge}.`);
}
ok(component.includes('ref={tabsRef}') && component.includes('data-overflow-start={tabEdges.start || undefined}') &&
  component.includes('data-overflow-end={tabEdges.end || undefined}'), 'Category tabs must report which edges are clipped.');
ok(component.includes("onFocus={event => { if (event.currentTarget.matches(':focus-visible')) event.currentTarget.scrollIntoView({ inline: 'nearest', block: 'nearest' }); }}"),
  'Only a keyboard-focused category tab may scroll clear of the faded edge; pointer focus must not move the tab under the pointer.');
