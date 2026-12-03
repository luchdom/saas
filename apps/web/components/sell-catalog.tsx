'use client';

import { Alert, Button, CircularProgress, Tab, Tabs, TextField } from '@mui/material';
import { useEffect, useRef, useState } from 'react';
import { loadCatalogAction } from '../app/dashboard/sell-actions';
import { CatalogQueryLifecycle } from '../lib/catalog-query-lifecycle';
import { catalogEntryInteraction } from '../lib/catalog-interaction-state';
import { AddIcon, BarcodeIcon, RegisterIcon } from './pos-icons';
import { DialogFrame } from './ui/dialog-frame';
import { EmptyState } from './ui/empty-state';
import { ErrorState } from './ui/error-state';
import { LoadingState } from './ui/loading-state';
import { NoticeBanner } from './ui/notice-banner';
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
  const text = type === 'Product' ? 'P' : type === 'Service' ? 'S' : type === 'Contract' ? 'C' : 'G';
  return <svg viewBox="0 0 48 48" aria-hidden="true" focusable="false"><rect x="5" y="5" width="38" height="38" rx="11" fill="currentColor" opacity=".14" /><path d="M16 17h16M16 24h12M16 31h9" fill="none" stroke="currentColor" strokeLinecap="round" strokeWidth="3" /><text x="24" y="29" textAnchor="middle" fill="currentColor" fontSize="15" fontWeight="800">{text}</text></svg>;
}

function CatalogMedia({ item }: Readonly<{ item: CatalogItem }>) {
  const [failed, setFailed] = useState(false);
  if (item.imageUrl && !failed) return <img className={styles.mediaImage} src={item.imageUrl} alt={item.name} onError={() => setFailed(true)} />;
  return <span className={styles.mediaFallback}><CatalogGlyph type={item.type} /></span>;
}

function ViewToggle({ value, onChange, disabled }: Readonly<{ value: CatalogView; onChange: (view: CatalogView) => void; disabled: boolean }>) {
  return <div className={styles.viewToggle} aria-label="Catalog view">
    <button type="button" disabled={disabled} aria-label="Show grid view" aria-pressed={value === 'grid'} data-selected={value === 'grid'} onClick={() => onChange('grid')}>
      <span aria-hidden="true" className={styles.gridGlyph}>▦</span><span>Grid</span>
    </button>
    <button type="button" disabled={disabled} aria-label="Show list view" aria-pressed={value === 'list'} data-selected={value === 'list'} onClick={() => onChange('list')}>
      <span aria-hidden="true" className={styles.listGlyph}>☰</span><span>List</span>
    </button>
  </div>;
}

function CatalogEntry({ item, view, onSelect, status }: Readonly<{ item: CatalogItem; view: CatalogView; onSelect: (item: CatalogItem) => void; status: CatalogStatus }>) {
  const availability = item.isAvailable ? 'Available' : 'Unavailable';
  const interaction = catalogEntryInteraction(status, item.isAvailable);
  const accessibleName = `${item.name}, ${typeLabel(item.type)}, ${formatAmount(item)}${item.metadata ? `, ${item.metadata}` : ''}${item.isAvailable ? ', choose for the next sale' : ', unavailable'}`;
  return <button type="button" className={`${styles.entry} ${view === 'list' ? styles.listEntry : ''}`} data-available={item.isAvailable} data-refreshing={status === 'loading' || undefined} disabled={interaction.disabled} onClick={() => onSelect(item)} aria-label={accessibleName}>
    <CatalogMedia item={item} />
    <span className={styles.entryCopy}>
      <div className={styles.entryTitleLine}>
        <span className={styles.entryName} title={item.name}>{item.name}</span>
        <span className={`${styles.typeBadge} ${styles[`type${item.type}`]}`}>{typeLabel(item.type)}</span>
      </div>
      {item.description ? <span className={styles.description}>{item.description}</span> : null}
      {item.metadata ? <span className={styles.metadata}>{item.metadata}</span> : null}
      {!item.isAvailable ? <span className={styles.unavailableText}>{availability}</span> : null}
    </span>
    <span className={styles.entryAction} aria-hidden="true">
      <strong>{formatAmount(item)}</strong>
      <span className={styles.addAffordance}><AddIcon /></span>
    </span>
  </button>;
}

export function SellCatalog({
  initialResult
}: Readonly<{
  initialResult: LoadCatalogResult;
}>) {
  const initialPage = initialResult.outcome === 'accepted' ? initialResult.data : null;
  const [catalog, setCatalog] = useState<CatalogPage | null>(initialPage);
  const [status, setStatus] = useState<CatalogStatus>(initialResult.outcome === 'accepted' ? 'ready' : initialResult.outcome);
  const [query, setQuery] = useState<CatalogQuery>({ type: 'Product', search: '', page: 1, pageSize: PAGE_SIZE });
  const [searchInput, setSearchInput] = useState('');
  const [view, setView] = useState<CatalogView>(resolveCatalogView(null, initialPage?.defaultView));
  const [intent, setIntent] = useState<TicketLineIntent | null>(null);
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

  useEffect(() => () => { if (searchTimer.current !== null) window.clearTimeout(searchTimer.current); }, []);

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
    try { result = await loadCatalogAction(next); } catch { result = { outcome: 'retry' }; }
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
    if (!catalogReady) return;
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
  const results = catalog?.items ?? [];
  const noMatches = status === 'ready' && Boolean(catalog) && results.length === 0 && searchActive;
  const noCategoryItems = status === 'ready' && Boolean(catalog) && results.length === 0 && !searchActive;
  const catalogReady = status === 'ready' && catalog !== null;
  const canShowCustomItem = catalogReady && !searchActive && currentType === 'Product';
  const canShowCustomGift = catalogReady && !searchActive && currentType === 'GiftCard';

  return <section className={styles.root} aria-label="Sell catalog">
    <div className={styles.tabsWrap}>
      <Tabs value={currentType} onChange={(_event, next: CatalogItemType) => changeType(next)} variant="scrollable" scrollButtons="auto" aria-label="Catalog types">
        {tabs.map(tab => <Tab disabled={!catalogReady} key={tab.type} value={tab.type} label={tab.label} />)}
      </Tabs>
    </div>

    <div className={styles.controls}>
      <TextField
        inputRef={searchField}
        className={styles.searchField}
        label="Search catalog"
        placeholder="Search products, services, packages, or gift cards"
        value={searchInput}
        onChange={event => changeSearch(event.target.value)} disabled={!catalogReady}
        inputProps={{ maxLength: 100 }}
      />
      <ViewToggle value={view} onChange={persistView} disabled={!catalogReady} />
    </div>

    <div className={styles.secondaryControls}>
      {canShowCustomItem ? <Button ref={customItemTrigger} variant="outlined" onClick={() => openDialog('item')}>Custom item</Button> : null}
      {canShowCustomGift ? <Button ref={customGiftTrigger} variant="outlined" onClick={() => openDialog('gift')}>Custom gift amount</Button> : null}
      <Button disabled startIcon={<BarcodeIcon aria-hidden="true" />}>Barcode unavailable</Button>
      <Button disabled startIcon={<RegisterIcon aria-hidden="true" />}>Register unavailable</Button>
    </div>
    <p className={styles.unavailableHelper}>Barcode scanning and register workflows are not available in this catalog selection surface.</p>

    {intent ? <NoticeBanner severity="success" role="status" ariaLive="polite"><strong>{intentLabel(intent)} is ready for the next sale.</strong> A sale has not been created.</NoticeBanner> : null}
    <p className={styles.liveRegion} aria-live="polite">{announcement}</p>

    <div className={styles.resultsRegion} aria-busy={status === 'loading' || undefined}>
      <div className={styles.resultHeader}>
        <h2 ref={resultsHeading} tabIndex={-1}>{query.search ? `Catalog results for “${query.search}”` : 'Catalog results'}</h2>
        <span>{catalog && status !== 'forbidden' ? (() => { const range = catalogPageRange(catalog); return range.total === 0 ? 'No items' : `${range.start}–${range.end} of ${range.total}`; })() : 'Catalog'}</span>
        {status === 'loading' ? <CircularProgress size={18} aria-label="Loading catalog" /> : null}
      </div>

      {!catalog && status === 'loading' ? <LoadingState label="Loading catalog" /> : null}
      {status === 'forbidden' ? <ErrorState message="You don’t have permission to view this catalog." /> : null}
      {status === 'retry' ? <Alert severity="error" action={<Button color="inherit" onClick={() => void load(query)}>Try again</Button>}>Couldn’t load the catalog. Check your connection and try again.</Alert> : null}
      {catalog && status !== 'forbidden' && status !== 'retry' ? <>
        {noMatches ? <div className={styles.emptyWithAction}><EmptyState title={`No matches for “${query.search}”`} description="Try another name, service, package, or gift-card term." /><Button variant="outlined" onClick={clearSearch}>Clear search</Button></div> : null}
        {noCategoryItems ? <EmptyState title={`No ${labelForType(currentType)} yet`} description="Catalog management will be available soon." /> : null}
        {!noMatches && !noCategoryItems ? <div className={view === 'grid' ? styles.grid : styles.list}>
          {results.map(item => <CatalogEntry item={item} key={item.id} onSelect={chooseItem} status={status} view={view} />)}
        </div> : null}
        {catalog.pagination.totalCount > 0 ? <nav className={styles.pagination} aria-label="Catalog pages">
          <Button disabled={catalog.pagination.page <= 1 || status === 'loading'} onClick={() => { if (searchTimer.current !== null) window.clearTimeout(searchTimer.current); void load({ ...queryRef.current, page: Math.max(1, catalog.pagination.page - 1) }, true); }}>Previous</Button>
          <span>Page {catalog.pagination.page}</span>
          <Button disabled={!catalog.pagination.hasNextPage || status === 'loading'} onClick={() => { if (searchTimer.current !== null) window.clearTimeout(searchTimer.current); void load({ ...queryRef.current, page: catalog.pagination.page + 1 }, true); }}>Next</Button>
        </nav> : null}
      </> : null}
    </div>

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
