'use client';

import { Alert, Button, CircularProgress, Drawer, TextField, useMediaQuery } from '@mui/material';
import { useEffect, useRef, useState } from 'react';
import { loadCatalogAction } from '../app/dashboard/sell-actions';
import { CatalogQueryLifecycle } from '../lib/catalog-query-lifecycle';
import { catalogEntryInteraction } from '../lib/catalog-interaction-state';
import type { PosShop } from '../lib/catalog-management-contracts';
import { CatalogTile } from './catalog-tile';
import {
  AddIcon, BarcodeIcon, CatalogIcon, CloseIcon, ListIcon, ParkedSaleIcon,
  ProfileIcon, RegisterIcon, ScheduleIcon, SearchIcon, SellIcon, ShoppingBagIcon
} from './pos-icons';
import { DialogFrame } from './ui/dialog-frame';
import { EmptyState } from './ui/empty-state';
import { ErrorState } from './ui/error-state';
import { LoadingState } from './ui/loading-state';
import {
  parseCatalogAmount,
  resolveCatalogView,
  catalogPageRange,
  createCatalogIntent,
  createCustomIntent,
  forbiddenCatalogPresentation,
  intentLabel,
  type CatalogItem,
  type CatalogItemType,
  type CatalogPage,
  type CatalogQuery,
  type CatalogView,
  type LoadCatalogResult,
  type TicketLineIntent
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

type CatalogStatus = 'ready' | 'loading' | 'forbidden' | 'retry';
type DialogKind = 'item' | 'gift' | null;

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

function CatalogEntry({ item, view, showType, onSelect, status }: Readonly<{
  item: CatalogItem;
  view: CatalogView;
  showType: boolean;
  onSelect: (item: CatalogItem) => void;
  status: CatalogStatus;
}>) {
  const interaction = catalogEntryInteraction(status, item.isAvailable);
  const amount = formatAmount(item);
  const accessibleName = [item.name, typeLabel(item.type), amount, item.metadata, item.description,
    item.isAvailable ? 'choose for the next sale' : 'unavailable'].filter(Boolean).join(', ');
  return (
    <button
      type="button"
      className={styles.entry}
      data-available={item.isAvailable}
      data-refreshing={status === 'loading' || undefined}
      disabled={interaction.disabled}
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
          {item.isAvailable ? item.metadata ?? item.description : 'Unavailable'}
        </span>
      </span>
      <strong className={styles.entryPrice}>{amount}</strong>
      {view === 'list' ? <span className={styles.addAffordance}><AddIcon /></span> : null}
    </button>
  );
}

function SaleTicket({ intent, amount, onClear, onClose }: Readonly<{
  intent: TicketLineIntent | null;
  amount: string | null;
  onClear: () => void;
  onClose?: () => void;
}>) {
  return (
    <aside className={styles.ticket} aria-label="Current Sale">
      <div className={styles.ticketHead}>
        <div className={styles.ticketTop}>
          <h2>Current Sale <span className={styles.count}>{intent ? 1 : 0}</span></h2>
          <button className={styles.clearTicket} type="button" onClick={onClear} disabled={!intent}>Clear all</button>
          {onClose ? <button className={styles.ticketClose} type="button" onClick={onClose} aria-label="Close current sale"><CloseIcon /></button> : null}
        </div>
        <button type="button" className={styles.customer} disabled title="Customer selection is unavailable">
          <span className={styles.customerAvatar}><ProfileIcon /></span>
          <span className={styles.customerText}><strong>Add customer</strong><span>Walk-in sale</span></span>
          <svg className={styles.customerChevron} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true"><path d="m9 6 6 6-6 6" /></svg>
        </button>
      </div>
      <div className={styles.ticketLines}>
        {intent ? (
          <div className={styles.ticketLine}>
            <span className={styles.thumbnail}><ShoppingBagIcon /></span>
            <span className={styles.ticketLineName}>
              <strong>{intent.name}</strong>
              <span>{intent.kind === 'catalog' ? typeLabel(intent.itemType) : intentLabel(intent)}</span>
            </span>
            <strong>{amount}</strong>
          </div>
        ) : null}
      </div>
      {intent ? (
        <div className={styles.ticketFoot}>
          <div><span>Subtotal</span><strong>{amount}</strong></div>
          <button type="button" disabled title="Checkout is unavailable">Checkout</button>
        </div>
      ) : (
        <div className={styles.ticketEmpty}>
          <span className={styles.bag}><ShoppingBagIcon /></span>
          <p><strong>No items yet</strong><span>Tap a product, service, contract or gift card to start a sale.</span></p>
        </div>
      )}
    </aside>
  );
}

export function SellCatalog({
  initialResult,
  tenantId,
  tenantName,
  shop,
  accountName,
  demoMode
}: Readonly<{
  initialResult: LoadCatalogResult;
  tenantId: string;
  tenantName: string;
  shop: PosShop | null;
  accountName: string;
  demoMode: boolean;
}>) {
  const initialPage = initialResult.outcome === 'accepted' ? initialResult.data : null;
  const [catalog, setCatalog] = useState<CatalogPage | null>(initialPage);
  const [status, setStatus] = useState<CatalogStatus>(initialResult.outcome === 'accepted' ? 'ready' : initialResult.outcome);
  const [query, setQuery] = useState<CatalogQuery>({ type: 'Product', search: '', page: 1, pageSize: PAGE_SIZE });
  const [searchInput, setSearchInput] = useState('');
  const [view, setView] = useState<CatalogView>(resolveCatalogView(null, initialPage?.defaultView));
  const [intent, setIntent] = useState<TicketLineIntent | null>(null);
  const [dateLabel, setDateLabel] = useState('');
  const [ticketOpen, setTicketOpen] = useState(false);
  const compact = useMediaQuery('(max-width: 900px)');
  const [dialog, setDialog] = useState<DialogKind>(null);
  const [itemName, setItemName] = useState('');
  const [amount, setAmount] = useState('');
  const [nameError, setNameError] = useState('');
  const [amountError, setAmountError] = useState('');
  const [announcement, setAnnouncement] = useState(initialPage ? `${initialPage.pagination.totalCount} catalog items found.` : '');
  const requestSequence = useRef(0);
  const queryRef = useRef(query);
  const queryLifecycle = useRef(new CatalogQueryLifecycle(query));
  const searchTimer = useRef<number | null>(null);
  const searchField = useRef<HTMLInputElement>(null);
  const resultsHeading = useRef<HTMLHeadingElement>(null);
  const customItemTrigger = useRef<HTMLButtonElement>(null);
  const customGiftTrigger = useRef<HTMLButtonElement>(null);
  const itemNameField = useRef<HTMLInputElement>(null);
  const itemAmountField = useRef<HTMLInputElement>(null);
  const giftAmountField = useRef<HTMLInputElement>(null);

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
    setIntent(null);
    let result: LoadCatalogResult;
    try { result = await loadCatalogAction(next, tenantId); } catch { result = { outcome: 'retry' }; }
    if (sequence !== requestSequence.current) return;
    if (result.outcome !== 'accepted') {
      if (result.outcome === 'forbidden') {
        const masked = forbiddenCatalogPresentation();
        setCatalog(masked.catalog);
        setIntent(masked.intent);
        setAnnouncement(masked.announcement);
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
    setCatalog(result.data);
    setStatus('ready');
    setAnnouncement(range.total === 0 ? 'No catalog items found.' : `Showing ${range.start} to ${range.end} of ${range.total} catalog items.`);
    if (focusResults) window.requestAnimationFrame(() => resultsHeading.current?.focus());
  }

  function chooseItem(item: CatalogItem) {
    if (status !== 'ready' || !catalog || !item.isAvailable) return;
    setIntent(createCatalogIntent(item));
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

  function openDialog(kind: Exclude<DialogKind, null>) {
    if (status !== 'ready' || !catalog) return;
    setItemName('');
    setAmount('');
    setNameError('');
    setAmountError('');
    setDialog(kind);
    window.setTimeout(() => (kind === 'item' ? itemNameField : giftAmountField).current?.focus(), 0);
  }

  function closeDialog() {
    const closed = dialog;
    setDialog(null);
    window.requestAnimationFrame(() => (closed === 'item' ? customItemTrigger : customGiftTrigger).current?.focus());
  }

  function submitCustom(event: React.FormEvent) {
    event.preventDefault();
    if (status !== 'ready' || !catalog) { closeDialog(); return; }
    const normalizedName = itemName.trim();
    const parsedAmount = parseCatalogAmount(amount);
    const nextNameError = dialog === 'item' && (!normalizedName || normalizedName.length > 160) ? 'Enter an item name of up to 160 characters.' : '';
    const nextAmountError = parsedAmount ? '' : 'Enter an amount from 0.01 to 1,000,000.00 using 12.50 or 12,50.';
    setNameError(nextNameError);
    setAmountError(nextAmountError);
    if (nextNameError) {
      window.requestAnimationFrame(() => itemNameField.current?.focus());
      return;
    }
    if (nextAmountError) {
      window.requestAnimationFrame(() => (dialog === 'item' ? itemAmountField : giftAmountField).current?.focus());
      return;
    }
    setIntent(createCustomIntent(dialog === 'item' ? 'custom-item' : 'custom-gift-amount', dialog === 'item' ? normalizedName : 'Custom gift amount', parsedAmount!));
    closeDialog();
  }

  const searchActive = query.search.length > 0;
  const currentType = query.type;
  const livePilot = !!shop && !demoMode;
  const results = (catalog?.items ?? []).filter(item => !livePilot || item.type === 'Product' || item.type === 'Service');
  const noMatches = status === 'ready' && Boolean(catalog) && results.length === 0 && searchActive;
  const noCategoryItems = status === 'ready' && Boolean(catalog) && results.length === 0 && !searchActive;
  const catalogReady = status === 'ready' && catalog !== null;
  const searchEnabled = catalog !== null && (status === 'ready' || status === 'loading');
  const canShowCustomItem = !livePilot && catalogReady && !searchActive && currentType === 'Product';
  const canShowCustomGift = !livePilot && catalogReady && !searchActive && currentType === 'GiftCard';
  const selectedItem = intent?.kind === 'catalog' ? results.find(item => item.id === intent.catalogItemId) : undefined;
  const selectedAmount = selectedItem ? formatAmount(selectedItem)
    : intent && intent.kind !== 'catalog'
      ? new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(Number(intent.decimalAmount))
      : null;

  const customAction = canShowCustomItem ? { kind: 'item', title: 'Custom item', ref: customItemTrigger } as const
    : canShowCustomGift ? { kind: 'gift', title: 'Custom gift amount', ref: customGiftTrigger } as const
      : null;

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
            <button type="button" disabled aria-label="Parked sales, unavailable" title="Parked sales are unavailable"><ParkedSaleIcon /></button>
            <button type="button" disabled aria-label="Register, unavailable" title="Register is unavailable"><RegisterIcon /></button>
            <button
              type="button"
              className={styles.mobileTicketButton}
              onClick={() => setTicketOpen(true)}
              aria-label={`Open current sale, ${intent ? '1 item' : 'no items'}`}
              aria-haspopup="dialog">
              <ShoppingBagIcon />{intent ? <span>1</span> : null}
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
      <p className={styles.liveRegion} role="status">
        {intent ? `${intent.name} selected for the current sale.` : ''}
      </p>

      <div className={styles.resultsRegion} aria-busy={status === 'loading' || undefined}>
      <div className={styles.resultHeader}>
        <h2 className={styles.liveRegion} ref={resultsHeading} tabIndex={-1}>{query.search ? `Catalog results for “${query.search}”` : 'Catalog results'}</h2>
        {status === 'loading' ? <CircularProgress size={18} aria-label="Loading catalog" /> : null}
      </div>

      {!catalog && status === 'loading' ? <LoadingState label="Loading catalog" /> : null}
      {status === 'forbidden' ? <ErrorState message="Catalog access changed or this tab is showing a previous shop." actionLabel="Reopen Sell" actionHref="/dashboard" /> : null}
      {status === 'retry' ? <Alert severity="error" action={<Button color="inherit" onClick={() => void load(query)}>Try again</Button>}>Couldn’t load the catalog. Check your connection and try again.</Alert> : null}
      {catalog && status !== 'forbidden' && status !== 'retry' ? <>
        {noMatches ? <div className={styles.emptyWithAction}><EmptyState title={`No matches for “${query.search}”`} description={livePilot ? 'Try another product or service name.' : 'Try another name, service, package, or gift-card term.'} /><Button variant="outlined" onClick={clearSearch}>Clear search</Button></div> : null}
        {noCategoryItems && !customAction ? <EmptyState title={`No ${labelForType(currentType)} yet`} description="There are no active items in this category." /> : null}
        {!noMatches && (!noCategoryItems || customAction) ? <div className={view === 'grid' ? styles.grid : styles.list}>
          {customAction ? (
            <button type="button" className={`${styles.entry} ${styles.customEntry}`} ref={customAction.ref} onClick={() => openDialog(customAction.kind)}>
              <span className={styles.thumbnail}><AddIcon /></span>
              <span className={styles.entryName}>{customAction.title}</span>
            </button>
          ) : null}
          {results.map(item => <CatalogEntry item={item} key={item.id} onSelect={chooseItem} status={status} view={view} showType={searchActive} />)}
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
      <SaleTicket intent={intent} amount={selectedAmount} onClear={() => setIntent(null)} />
    </div>
    <Drawer
      anchor="right"
      open={compact && ticketOpen}
      onClose={() => setTicketOpen(false)}
      slotProps={{ paper: { className: styles.mobileTicket, role: 'dialog', 'aria-label': 'Current sale' } }}>
      <SaleTicket intent={intent} amount={selectedAmount} onClear={() => setIntent(null)} onClose={() => setTicketOpen(false)} />
    </Drawer>

    <DialogFrame open={catalogReady && dialog === 'item'} title="Custom item" onClose={closeDialog} actions={<><Button onClick={closeDialog}>Cancel</Button><Button variant="contained" type="submit" form="custom-item-form">Add custom item</Button></>} stackActions>
      <form id="custom-item-form" onSubmit={submitCustom} className={styles.dialogForm} noValidate>
        <p>Use this only to prepare an item for the next sale. It does not create a catalog record or sale.</p>
        <TextField inputRef={itemNameField} label="Item name" value={itemName} onChange={event => setItemName(event.target.value)} onBlur={() => setNameError(!itemName.trim() || itemName.trim().length > 160 ? 'Enter an item name of up to 160 characters.' : '')} error={Boolean(nameError)} helperText={nameError} required inputProps={{ maxLength: 160 }} />
        <TextField inputRef={itemAmountField} label="Amount (BRL)" value={amount} onChange={event => setAmount(event.target.value)} onBlur={() => setAmountError(parseCatalogAmount(amount) ? '' : 'Enter an amount from 0.01 to 1,000,000.00 using 12.50 or 12,50.')} error={Boolean(amountError)} helperText={amountError} required inputMode="decimal" />
      </form>
    </DialogFrame>

    <DialogFrame open={catalogReady && dialog === 'gift'} title="Custom gift amount" onClose={closeDialog} actions={<><Button onClick={closeDialog}>Cancel</Button><Button variant="contained" type="submit" form="custom-gift-form">Add gift amount</Button></>} stackActions>
      <form id="custom-gift-form" onSubmit={submitCustom} className={styles.dialogForm} noValidate>
        <p>Use this only to prepare a gift amount for the next sale. It does not issue a gift card or create a sale.</p>
        <TextField inputRef={giftAmountField} label="Amount (BRL)" value={amount} onChange={event => setAmount(event.target.value)} onBlur={() => setAmountError(parseCatalogAmount(amount) ? '' : 'Enter an amount from 0.01 to 1,000,000.00 using 12.50 or 12,50.')} error={Boolean(amountError)} helperText={amountError} required inputMode="decimal" />
      </form>
    </DialogFrame>
  </section>;
}
