'use client';

import { Alert, Box, Button, CircularProgress, Drawer, useMediaQuery } from '@mui/material';
import { useCallback, useEffect, useRef, useState } from 'react';
import { loadCatalogAction } from '../app/dashboard/sell-actions';
import { type SellPersonChoice } from '../app/dashboard/sell-people-actions';
import { CatalogQueryLifecycle } from '../lib/catalog-query-lifecycle';
import { catalogEntryInteraction } from '../lib/catalog-interaction-state';
import type { PosShop } from '../lib/catalog-management-contracts';
import { CurrentSale, type SalePickerTarget } from './current-sale';
import { ParkedSales } from './parked-sales';
import { SaleCustomTip } from './sale-custom-tip';
import { SaleReview, type SaleReviewQuote } from './sale-review';
import { SellPersonPicker } from './sell-person-picker';
import { useSavedSale } from './use-saved-sale';
import { matchesSaleTarget, saleMoney, saleUnits, type SaleCommand, type SaleTarget } from '../lib/sale-draft-contracts';
import { CatalogTile } from './catalog-tile';
import {
  AddIcon, BarcodeIcon, CatalogIcon, ListIcon, ParkedSaleIcon,
  RegisterIcon, ScheduleIcon, SearchIcon, SellIcon, ShoppingBagIcon
} from './pos-icons';
import { EmptyState } from './ui/empty-state';
import { ErrorState } from './ui/error-state';
import { LoadingState } from './ui/loading-state';
import {
  resolveCatalogView,
  catalogPageRange,
  forbiddenCatalogPresentation,
  type CatalogItem,
  type CatalogItemType,
  type CatalogPage,
  type CatalogQuery,
  type CatalogView,
  type LoadCatalogResult
} from '../lib/catalog-contracts';
import styles from './sell-catalog.module.css';

const PAGE_SIZE = 24 as const;
const VIEW_STORAGE_KEY = 'saas.sell-catalog-view';
const saleDateFormat = new Intl.DateTimeFormat('en-US', { weekday: 'long', month: 'long', day: 'numeric' });
const tabs: ReadonlyArray<{ type: CatalogItemType; label: string }> = [
  { type: 'Product', label: 'Products' },
  { type: 'Service', label: 'Services' },
  { type: 'Contract', label: 'Contracts' },
  { type: 'GiftCard', label: 'Gift Cards' }
];

type SaleEditor =
  | { kind: 'person'; picker: SalePickerTarget; revision: Required<SaleTarget> }
  | { kind: 'custom-tip'; revision: Required<SaleTarget> };

type CatalogStatus = 'ready' | 'loading' | 'forbidden' | 'retry';

function labelForType(type: CatalogItemType): string {
  return tabs.find(tab => tab.type === type)?.label ?? 'Catalog';
}

function typeLabel(type: CatalogItemType): string {
  if (type === 'GiftCard') return 'Gift';
  if (type === 'Contract') return 'Package';
  return type;
}

function formatAmount(item: CatalogItem): string {
  if (item.displayAmount === null) return 'Amount unavailable';
  try {
    return new Intl.NumberFormat('pt-BR', { style: 'currency', currency: item.currency, minimumFractionDigits: 2 }).format(item.displayAmount);
  } catch {
    return `${item.currency} ${item.displayAmount.toFixed(2)}`;
  }
}

function CatalogGlyph({ type }: Readonly<{ type: CatalogItemType }>) {
  const Icon = type === 'Service' ? ScheduleIcon : type === 'Product' ? CatalogIcon : ShoppingBagIcon;
  return <Icon />;
}

function CatalogMedia({ item }: Readonly<{ item: CatalogItem }>) {
  const [failed, setFailed] = useState(false);
  if (item.imageUrl && !failed) return <img className={styles.mediaImage} src={item.imageUrl} alt="" onError={() => setFailed(true)} />;
  if (item.icon || item.tileColor) return <CatalogTile className={styles.thumbnail} type={item.type} icon={item.icon} color={item.tileColor}/>;
  return <span className={styles.thumbnail} data-type={item.type}><CatalogGlyph type={item.type} /></span>;
}

function ViewToggle({ value, onChange, disabled }: Readonly<{ value: CatalogView; onChange: (view: CatalogView) => void; disabled: boolean }>) {
  return <div className={styles.viewToggle} role="group" aria-label="Catalog view">
    <button type="button" disabled={disabled} aria-label="Show grid view" title="Card view" aria-pressed={value === 'grid'} onClick={() => onChange('grid')}>
      <SellIcon />
    </button>
    <button type="button" disabled={disabled} aria-label="Show list view" title="List view" aria-pressed={value === 'list'} onClick={() => onChange('list')}>
      <ListIcon />
    </button>
  </div>;
}

function CatalogEntry({ item, view, showType, onSelect, status, canAdd }: Readonly<{
  item: CatalogItem;
  view: CatalogView;
  showType: boolean;
  onSelect: (item: CatalogItem) => void;
  status: CatalogStatus;
  canAdd: boolean;
}>) {
  const supported = item.type === 'Product' || item.type === 'Service';
  const interaction = catalogEntryInteraction(status, item.isAvailable && supported);
  const amount = formatAmount(item);
  const accessibleName = [item.name, typeLabel(item.type), amount, item.metadata, item.description,
    !supported ? 'Unavailable for sale' : item.isAvailable && canAdd ? 'Add to Current Sale' : 'unavailable'].filter(Boolean).join(', ');
  return (
    <button
      type="button"
      className={styles.entry}
      data-available={item.isAvailable && supported}
      data-refreshing={status === 'loading' || undefined}
      disabled={interaction.disabled || !canAdd}
      onClick={() => onSelect(item)}
      aria-label={accessibleName}
      title={item.description ?? undefined}>
      <CatalogMedia item={item} />
      <span className={styles.entryCopy}>
        <span className={styles.entryName}>
          {item.name}
          {showType ? <span className={styles.typeBadge} data-type={item.type}>{typeLabel(item.type)}</span> : null}
        </span>
        <span className={styles.metadata} data-low-stock={item.metadata?.toLowerCase() === 'low stock' || undefined}>
          {!supported ? 'Unavailable for sale' : item.isAvailable ? item.metadata ?? item.description : 'Unavailable'}
        </span>
      </span>
      <strong className={styles.entryPrice}>{amount}</strong>
      {view === 'list' ? <span className={styles.addAffordance}><AddIcon /></span> : null}
    </button>
  );
}

export function SellCatalog({
  initialResult,
  tenantId,
  workspaceScope,
  peopleEnabled,
  tenantName,
  shop,
  accountName,
  demoMode
}: Readonly<{
  initialResult: LoadCatalogResult;
  tenantId: string;
  workspaceScope: string;
  peopleEnabled: boolean;
  tenantName: string;
  shop: PosShop | null;
  accountName: string;
  demoMode: boolean;
}>) {
  const initialPage = initialResult.outcome === 'accepted' ? initialResult.data : null;
  const [catalog, setCatalog] = useState<CatalogPage | null>(initialPage);
  const [catalogStatus, setStatus] = useState<CatalogStatus>(initialResult.outcome === 'accepted' ? 'ready' : initialResult.outcome);
  const [query, setQuery] = useState<CatalogQuery>({ type: 'Product', search: '', page: 1, pageSize: PAGE_SIZE });
  const [searchInput, setSearchInput] = useState('');
  const [view, setView] = useState<CatalogView>(resolveCatalogView(null, initialPage?.defaultView));
  const draftEnabled = peopleEnabled && initialResult.outcome !== 'forbidden';
  const sale = useSavedSale(draftEnabled, { tenantId, scope: workspaceScope, registerId: shop?.registerId ?? null });
  const draftDenied = draftEnabled && sale.response?.outcome === 'forbidden';
  const status = draftDenied ? 'forbidden' : catalogStatus;
  const [editor, setEditor] = useState<SaleEditor | null>(null);
  const [dateLabel, setDateLabel] = useState('');
  const [ticketOpen, setTicketOpen] = useState(false);
  const compact = useMediaQuery('(max-width: 900px)');
  const [parkedOpen, setParkedOpen] = useState(false);
  const [reviewOpen, setReviewOpen] = useState(false);
  const [quote, setQuote] = useState<SaleReviewQuote | null>(null);
  const [reviewPending, setReviewPending] = useState(false);
  const desktopHeading = useRef<HTMLHeadingElement>(null);
  const drawerHeading = useRef<HTMLHeadingElement>(null);
  const drawerTrigger = useRef<HTMLButtonElement>(null);
  const parkedTrigger = useRef<HTMLButtonElement>(null);
  const catalogMedia = useRef(new Map(initialPage?.items.map(item => [item.id, item])));
  const [announcement, setAnnouncement] = useState(initialPage ? `${initialPage.pagination.totalCount} catalog items found.` : '');
  const requestSequence = useRef(0);
  const queryRef = useRef(query);
  const queryLifecycle = useRef(new CatalogQueryLifecycle(query));
  const searchTimer = useRef<number | null>(null);
  const searchField = useRef<HTMLInputElement>(null);
  const resultsHeading = useRef<HTMLHeadingElement>(null);
  const resetDraftAccess = sale.loseAccess;
  const loseAccess = useCallback(() => {
    requestSequence.current++;
    const masked = forbiddenCatalogPresentation();
    setCatalog(masked.catalog);
    resetDraftAccess();
    catalogMedia.current.clear();
    setAnnouncement(masked.announcement);
    setStatus('forbidden');
    setEditor(null);
    setTicketOpen(false);
    setParkedOpen(false);
    setReviewOpen(false);
    setQuote(null);
  }, [resetDraftAccess]);
  useEffect(() => {
    if (draftDenied && catalogStatus !== 'forbidden') loseAccess();
  }, [catalogStatus, draftDenied, loseAccess]);

  useEffect(() => {
    if (!initialPage) return;
    try {
      const stored = window.localStorage.getItem(VIEW_STORAGE_KEY);
      const next = resolveCatalogView(stored, initialPage.defaultView);
      if (stored !== null && stored !== next && process.env.NODE_ENV === 'development') console.warn('Ignoring an invalid Sell catalog view preference.');
      setView(next);
    } catch {
      setView(resolveCatalogView(null, initialPage.defaultView));
    }
  }, [initialPage]);

  useEffect(() => {
    setDateLabel(saleDateFormat.format(new Date()));
    return () => { if (searchTimer.current !== null) window.clearTimeout(searchTimer.current); };
  }, []);

  function persistView(next: CatalogView) {
    setView(next);
    try { window.localStorage.setItem(VIEW_STORAGE_KEY, next); } catch { /* Device preference is optional. */ }
  }

  async function load(next: CatalogQuery, focusResults = false) {
    const sequence = ++requestSequence.current;
    next = queryLifecycle.current.immediate(next);
    queryRef.current = next;
    setQuery(next);
    setStatus('loading');
    let result: LoadCatalogResult;
    try { result = await loadCatalogAction(next, tenantId, workspaceScope); } catch { result = { outcome: 'retry' }; }
    if (sequence !== requestSequence.current) return;
    if (result.outcome !== 'accepted') {
      if (result.outcome === 'forbidden') {
        loseAccess();
      }
      setStatus(result.outcome);
      return;
    }
    const range = catalogPageRange(result.data);
    if (range.start === 0 && range.total > 0) {
      const lastPage = Math.ceil(range.total / result.data.pagination.pageSize);
      void load({ ...next, page: lastPage }, focusResults);
      return;
    }
    for (const item of result.data.items) catalogMedia.current.set(item.id, item);
    setCatalog(result.data);
    setStatus('ready');
    setAnnouncement(range.total === 0 ? 'No catalog items found.' : `Showing ${range.start} to ${range.end} of ${range.total} catalog items.`);
    if (focusResults) window.requestAnimationFrame(() => resultsHeading.current?.focus());
  }

  function chooseItem(item: CatalogItem) {
    if (status !== 'ready' || !catalog || !item.isAvailable || !canAdd) return;
    if (item.type === 'Product' || item.type === 'Service') sale.submit({ kind: 'AddItem', catalogItemId: item.id });
  }

  function changeType(type: CatalogItemType) {
    if (!catalogReady) return;
    if (searchTimer.current !== null) window.clearTimeout(searchTimer.current);
    void load({ ...queryRef.current, type, page: 1, search: searchInput.trim() });
  }

  function clearSearch() {
    if (!catalogReady) return;
    if (searchTimer.current !== null) window.clearTimeout(searchTimer.current);
    setSearchInput('');
    void load({ ...queryRef.current, page: 1, search: '' });
    window.requestAnimationFrame(() => searchField.current?.focus());
  }

  function changeSearch(value: string) {
    if (!searchEnabled) return;
    const nextInput = value.slice(0, 100);
    setSearchInput(nextInput);
    if (searchTimer.current !== null) window.clearTimeout(searchTimer.current);
    const ticket = queryLifecycle.current.schedule(nextInput.trim());
    searchTimer.current = window.setTimeout(() => {
      searchTimer.current = null;
      const next = queryLifecycle.current.consume(ticket);
      if (next) void load(next);
    }, 350);
  }

  const searchActive = query.search.length > 0;
  const currentType = query.type;
  const livePilot = !!shop && !demoMode;
  const results = (catalog?.items ?? []).filter(item => !livePilot || item.type === 'Product' || item.type === 'Service');
  const noMatches = status === 'ready' && Boolean(catalog) && results.length === 0 && searchActive;
  const noCategoryItems = status === 'ready' && Boolean(catalog) && results.length === 0 && !searchActive;
  const catalogReady = status === 'ready' && catalog !== null;
  const searchEnabled = catalog !== null && (status === 'ready' || status === 'loading');
  const register = status !== 'forbidden' && sale.response?.outcome === 'accepted' ? sale.response.value : null;
  const active = register?.active ?? null;
  const count = saleUnits(active);
  const parkedCount = register?.parked.length ?? 0;
  const canAdd = !!register && !sale.locked;
  const currentQuote = quote && register && quote.revision.version === register.version
    ? { ...quote, revision: register } : null;

  const displayedTicket = { ticketId: active?.id ?? null };
  const currentEditor = editor && matchesSaleTarget(register, editor.revision) ? editor : null;
  const picker = currentEditor?.kind === 'person' ? currentEditor.picker : null;
  const announceSale = sale.announce;
  const focusTicket = useCallback(() => {
    window.requestAnimationFrame(() => (compact ? ticketOpen ? drawerHeading : drawerTrigger : desktopHeading).current?.focus());
  }, [compact, ticketOpen]);

  useEffect(() => {
    if (!register || !editor || currentEditor) return;
    setEditor(open => open === editor ? null : open);
    announceSale('Current Sale changed. Open the editor again to edit the latest ticket.');
    focusTicket();
  }, [announceSale, currentEditor, editor, focusTicket, register]);

  function openEditor(target?: SalePickerTarget) {
    if (!register) return;
    const revision = { ...displayedTicket, version: register.version };
    setEditor(target ? { kind: 'person', picker: target, revision } : { kind: 'custom-tip', revision });
  }

  function closeEditor(target: SaleEditor) {
    setEditor(open => open === target ? null : open);
  }

  function command(command: SaleCommand) {
    if (command.kind === 'Park' || command.kind === 'Clear') {
      sale.submit(command, () => {
        sale.announce(command.kind === 'Park' ? 'Sale parked.' : 'Sale cleared.');
        focusTicket();
      }, displayedTicket);
    } else {
      sale.submit(command);
    }
  }

  function changePerson(target: Extract<SaleEditor, { kind: 'person' }>, choice: SellPersonChoice | null) {
    const id = choice?.person.id ?? null;
    const { picker } = target;
    const command: SaleCommand = picker.kind === 'client' ? { kind: 'SetCustomer', customerId: id }
      : picker.kind === 'staff' ? { kind: 'SetProvider', lineId: picker.lineId, staffId: id }
        : { kind: 'SetTipRecipient', staffId: id };
    sale.submit(command, () => {
      closeEditor(target);
      sale.announce(id ? 'Sale assignment saved.' : 'Sale assignment removed.');
    }, target.revision);
  }

  function reviewSale() {
    const submitted = sale.submit({ kind: 'ReviewTotals' }, (value, previous) => {
      if (value.active) {
        setQuote({ revision: value, previousTotal: previous.active?.total ?? value.active.total });
        sale.announce(value.active.lines.some(line => !line.available) ? 'The sale contains unavailable items.'
          : `Reviewed amount due ${saleMoney(value.active.total)}.`);
      }
      setReviewPending(false);
    }, displayedTicket);
    if (!submitted) return;
    setReviewOpen(true);
    setQuote(null);
    setReviewPending(true);
  }

  function problemFeedback() {
    if (!sale.problem) return null;
    return <Alert severity="error" action={sale.problem.retry ?
      <Button color="inherit" onClick={sale.retry} disabled={sale.checking}>Try again</Button> : undefined}>{sale.problem.message}</Alert>;
  }

  const beforeLoad = !sale.response ? <LoadingState label="Loading current sale" /> : null;
  const blockedContent = register ? null : <Box sx={{ p: 2 }}>
    {beforeLoad ?? (sale.response?.outcome === 'unconfigured' ? <ErrorState message="Ask a shop manager to set up a register for this location." />
      : sale.response?.outcome === 'forbidden' || status === 'forbidden' ? <ErrorState message={peopleEnabled ? 'Current sale access changed.' : 'Current sale requires an authorized shop account.'}
        actionLabel={peopleEnabled ? 'Reopen Sell' : undefined} actionHref={peopleEnabled ? '/dashboard' : undefined} />
        : <Alert severity="error" action={<Button color="inherit" onClick={sale.retry}>Try again</Button>}>Couldn't load the current sale.</Alert>)}
  </Box>;
  const ticketProps = {
    ticket: active, disabled: sale.locked, catalogMedia: catalogMedia.current, blockedContent,
    onCommand: command, onPick: openEditor, onCustomTip: () => openEditor(), onReview: reviewSale,
    feedback: problemFeedback() ?? (active?.pricingChanged && !reviewOpen ? <Alert severity="warning">Prices or taxes changed. Review the updated total.</Alert> : null)
  };

  return <section className={styles.root} aria-label="Sell catalog">
    <div className={styles.catalog}>
      <div className={styles.catalogHead}>
        <div className={styles.titleRow}>
          <div>
            <h1>New Sale</h1>
            {status !== 'forbidden' ? <p>{[dateLabel, tenantName, shop?.locationName, shop?.registerName, accountName].filter(Boolean).join(' · ')}{demoMode ? <span className={styles.demoLabel} title="Sample data may be reset"> · Demo data</span> : null}</p> : null}
          </div>
          <div className={styles.headActions}>
            <button type="button" disabled aria-label="Scan barcode, unavailable" title="Scan barcode is unavailable"><BarcodeIcon /></button>
            <button ref={parkedTrigger} type="button" className={styles.parkedButton} disabled={!register}
              aria-label={`Parked sales, ${parkedCount} on hold`} title="Parked sales" aria-haspopup="dialog" onClick={() => setParkedOpen(true)}>
              <ParkedSaleIcon />{parkedCount > 0 ? <span>{parkedCount}</span> : null}
            </button>
            <button type="button" disabled aria-label="Register, unavailable" title="Register is unavailable"><RegisterIcon /></button>
            <button
              ref={drawerTrigger}
              type="button"
              className={styles.mobileTicketButton}
              disabled={status === 'forbidden'}
              onClick={() => setTicketOpen(true)}
              aria-label={`Open current sale, ${count} ${count === 1 ? 'item' : 'items'}`}
              aria-haspopup="dialog">
              <ShoppingBagIcon />{count > 0 ? <span>{count}</span> : null}
            </button>
          </div>
        </div>
        <div className={styles.search}>
          <SearchIcon />
          <input
            ref={searchField}
            type="search"
            aria-label="Search catalog"
            placeholder={livePilot ? 'Search products and services…' : 'Search products, services, gift cards…'}
            value={searchInput}
            onChange={event => changeSearch(event.target.value)}
            disabled={!searchEnabled}
            maxLength={100}
          />
        </div>
        <div className={styles.tabsRow}>
          <div className={styles.tabs} role="group" aria-label="Catalog types">
            {tabs.filter(tab => !livePilot || tab.type === 'Product' || tab.type === 'Service').map(tab => (
              <button
                type="button"
                key={tab.type}
                data-type={tab.type}
                aria-pressed={currentType === tab.type}
                disabled={!catalogReady}
                onClick={() => changeType(tab.type)}>
                <span className={styles.tabDot} />{tab.label}
              </button>
            ))}
          </div>
          <ViewToggle value={view} onChange={persistView} disabled={!catalogReady} />
        </div>
      </div>
      <p className={styles.liveRegion} aria-live="polite">{announcement}</p>
      <p className={styles.liveRegion} role="status">{sale.announcement}</p>
    <p className={styles.liveRegion} role="status">
      {register?.peopleDetached ? 'A previous customer or staff selection is no longer available.' : ''}
    </p>
    {sale.busy ? <span className={styles.liveRegion} role="status">Saving current sale…</span> : null}

    <div className={styles.resultsRegion} aria-busy={status === 'loading' || undefined}>
      <div className={styles.resultHeader}>
        <h2 className={styles.liveRegion} ref={resultsHeading} tabIndex={-1}>{query.search ? `Catalog results for “${query.search}”` : 'Catalog results'}</h2>
        {status === 'loading' ? <CircularProgress size={18} aria-label="Loading catalog" /> : null}
      </div>

      {!catalog && status === 'loading' ? <LoadingState label="Loading catalog" /> : null}
      {status === 'forbidden' ? <ErrorState message="Catalog access changed or this tab is showing a previous shop." actionLabel="Reopen Sell" actionHref="/dashboard" /> : null}
      {status === 'retry' ? <Alert severity="error" action={<Button color="inherit" onClick={() => void load(query)}>Try again</Button>}>Couldn’t load the catalog. Check your connection and try again.</Alert> : null}
      {catalog && status !== 'forbidden' && status !== 'retry' ? <>
        {noMatches ? <div className={styles.emptyWithAction}><EmptyState title={`No matches for “${query.search}”`} description={livePilot ? 'Try another product or service name.' : 'Try another catalog item name.'} /><Button variant="outlined" onClick={clearSearch}>Clear search</Button></div> : null}
        {noCategoryItems ? <EmptyState title={`No ${labelForType(currentType)} yet`} description="There are no active items in this category." /> : null}
        {!noMatches && !noCategoryItems ? <div className={view === 'grid' ? styles.grid : styles.list}>
          {results.map(item => <CatalogEntry item={item} key={item.id} onSelect={chooseItem} status={status} view={view} showType={searchActive} canAdd={canAdd} />)}
        </div> : null}
        {catalog.pagination.totalCount > catalog.pagination.pageSize ? <nav className={styles.pagination} aria-label="Catalog pages">
          <Button disabled={catalog.pagination.page <= 1 || status === 'loading'} onClick={() => { if (searchTimer.current !== null) window.clearTimeout(searchTimer.current); void load({ ...queryRef.current, page: Math.max(1, catalog.pagination.page - 1) }, true); }}>Previous</Button>
          <span>Page {catalog.pagination.page}</span>
          <Button disabled={!catalog.pagination.hasNextPage || status === 'loading'} onClick={() => { if (searchTimer.current !== null) window.clearTimeout(searchTimer.current); void load({ ...queryRef.current, page: catalog.pagination.page + 1 }, true); }}>Next</Button>
        </nav> : null}
      </> : null}
      </div>
    </div>
    <div className={styles.desktopTicket}>
      <CurrentSale {...ticketProps} headingRef={desktopHeading} />
    </div>
    <Drawer
      anchor="right"
      open={compact && ticketOpen && status !== 'forbidden'}
      onClose={() => setTicketOpen(false)}
      slotProps={{
        paper: { className: styles.mobileTicket, role: 'dialog', 'aria-label': 'Current Sale', 'aria-modal': true },
        transition: { onEntered: () => drawerHeading.current?.focus() }
      }}>
      <CurrentSale {...ticketProps} headingRef={drawerHeading} onClose={() => setTicketOpen(false)} />
    </Drawer>

    {currentEditor?.kind === 'person' && picker ? <SellPersonPicker
      kind={picker.kind} tenantId={tenantId} workspaceScope={workspaceScope}
      currentId={(picker.kind === 'client' ? active?.customer?.id : picker.kind === 'tip' ? active?.tip.recipient?.id
        : active?.lines.find(line => line.id === picker.lineId)?.provider?.id) ?? null}
      onPick={choice => changePerson(currentEditor, choice)} onRemove={() => changePerson(currentEditor, null)}
      onClose={() => closeEditor(currentEditor)}
      onAccessLost={loseAccess} saving={sale.busy || sale.locked} feedback={problemFeedback()}
    /> : null}
    {currentEditor?.kind === 'custom-tip' ? <SaleCustomTip
      value={active?.tip.mode === 'amount' ? active.tip.value : null} pending={sale.busy} unavailable={sale.locked}
      feedback={problemFeedback()} onClose={() => closeEditor(currentEditor)}
      onApply={value => sale.submit({ kind: 'SetTip', tipMode: value ? 'amount' : 'none', tipValue: value },
        () => closeEditor(currentEditor), currentEditor.revision)} /> : null}
    {register && parkedOpen ? <ParkedSales tickets={register.parked} active={count > 0} busy={sale.busy || sale.locked}
      feedback={problemFeedback()} onClose={() => setParkedOpen(false)}
      onResume={ticket => sale.submit({ kind: 'Resume', parkedTicketId: ticket.id }, (_value, previous) => {
        setParkedOpen(false);
        if (compact) setTicketOpen(true);
        else focusTicket();
        sale.announce(`Resumed ticket #${ticket.ticketNumber}.${saleUnits(previous.active) ? ' The previous sale was parked.' : ''}`);
      }, displayedTicket)}
      onDiscard={ticket => sale.submit({ kind: 'Discard', parkedTicketId: ticket.id }, value => {
        if (value.parked.length === 0) {
          setParkedOpen(false);
          window.requestAnimationFrame(() => parkedTrigger.current?.focus());
        }
        sale.announce(`Discarded ticket #${ticket.ticketNumber}.`);
      })} /> : null}
    {register && reviewOpen ? <SaleReview quote={currentQuote} pending={reviewPending && !sale.problem}
      feedback={problemFeedback() ?? (quote && !currentQuote ? <Alert severity="warning" action={
        <Button color="inherit" onClick={reviewSale} disabled={sale.locked}>Check again</Button>}>
        This sale changed. Check the totals again.</Alert> : null)}
      onClose={() => { setReviewOpen(false); setQuote(null); setReviewPending(false); }} /> : null}
  </section>;
}
