'use client';

import { Alert, Button, InputAdornment, Stack } from '@mui/material';
import { useEffect, useRef, useState } from 'react';
import { ArchiveCatalogDialog } from '../../../components/archive-catalog-dialog';
import { CatalogItemEditor } from '../../../components/catalog-item-editor';
import { CatalogManagementCard } from '../../../components/catalog-management-card';
import { CatalogIcon, AddIcon, SearchIcon } from '../../../components/pos-icons';
import { TaxRatesDialog } from '../../../components/tax-rates-dialog';
import { EmptyState } from '../../../components/ui/empty-state';
import { Field } from '../../../components/ui/field';
import { LoadingState } from '../../../components/ui/loading-state';
import cardStyles from '../../../components/catalog-management.module.css';
import {
  MANAGEMENT_PAGE_SIZE, pricingModeText, type ManagedItem, type ManagedPage, type ManagedQuery, type ManagedType, type TaxRate
} from '../../../lib/catalog-management-contracts';
import { archiveCatalogItemAction, loadManagedCatalogAction, registerTaxRateAction, saveCatalogItemAction } from './actions';
import styles from './catalog-page.module.css';

type OpenDialog =
  | { kind: 'item'; item?: never; requestId: string }
  | { kind: 'item'; item: ManagedItem; requestId?: never }
  | { kind: 'archive'; item: ManagedItem }
  | { kind: 'tax' };
type ListState = 'ready' | 'loading' | 'retry' | 'forbidden';

export function CatalogManager({ tenantId, initial, initialRates, pricesIncludeTax }: Readonly<{
  tenantId: string; initial: ManagedPage; initialRates: TaxRate[]; pricesIncludeTax: boolean
}>) {
  const [query, setQuery] = useState<ManagedQuery>({ type: 'Product', page: 1, search: '' });
  const [list, setList] = useState(initial);
  const [listState, setListState] = useState<ListState>('ready');
  const [rates, setRates] = useState(initialRates);
  const [dialog, setDialog] = useState<OpenDialog | null>(null);
  const [message, setMessage] = useState('');
  const serial = useRef(0);
  const searchTimer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const addButton = useRef<HTMLButtonElement>(null);

  useEffect(() => () => {
    serial.current++;
    if (searchTimer.current) clearTimeout(searchTimer.current);
  }, []);

  function browse(next: ManagedQuery, debounce = false) {
    if (searchTimer.current) clearTimeout(searchTimer.current);
    const request = ++serial.current;
    setQuery(next);
    setListState('loading');
    async function load() {
      try {
        const result = await loadManagedCatalogAction(tenantId, { ...next, search: next.search.trim() });
        if (request !== serial.current) return;
        if (result.outcome === 'accepted') {
          const lastPage = Math.max(1, Math.ceil(result.value.pagination.totalCount / MANAGEMENT_PAGE_SIZE));
          if (next.page > lastPage) {
            browse({ ...next, page: lastPage });
            return;
          }
          setList(result.value);
          setListState('ready');
        } else {
          setListState(result.outcome);
          if (result.outcome === 'forbidden') setDialog(null);
        }
      } catch {
        if (request === serial.current) setListState('retry');
      }
    }
    if (debounce) searchTimer.current = setTimeout(() => void load(), 230);
    else void load();
  }

  function changeType(type: ManagedType) {
    if (type !== query.type) browse({ type, page: 1, search: '' });
  }

  function close() { setDialog(null); }

  function refreshList(notice: string) {
    close();
    setMessage(notice);
    browse(query);
    requestAnimationFrame(() => addButton.current?.focus());
  }

  function loseAccess() {
    serial.current++;
    if (searchTimer.current) clearTimeout(searchTimer.current);
    close();
    setMessage('');
    setListState('forbidden');
  }

  const unavailable = listState === 'forbidden';
  const label = query.type === 'Product' ? 'Products' : 'Services';
  const total = list.pagination.totalCount;
  return (
    <section className={styles.page} aria-labelledby="catalog-heading">
      <header className={styles.header}>
        <div className={styles.titleRow}>
          <div>
            <h1 id="catalog-heading">Catalog</h1>
            {!unavailable ? <p>{listState === 'ready' ? `${total} ${total === 1 ? 'item' : 'items'} · ` : ''}{pricingModeText(pricesIncludeTax)}</p> : null}
          </div>
          {!unavailable ? (
            <div className={styles.headerActions}>
              <Button variant="outlined" onClick={() => setDialog({ kind: 'tax' })}>Tax rates</Button>
              <Button variant="contained" ref={addButton} startIcon={<AddIcon/>} onClick={() => setDialog({ kind: 'item', requestId: crypto.randomUUID() })}>Add item</Button>
            </div>
          ) : null}
        </div>
        {!unavailable ? <>
          <Field id="catalog-category-search" size="small" type="search" label="Search this category" value={query.search}
            className={styles.search} onChange={e => browse({ ...query, page: 1, search: e.target.value }, true)}
            slotProps={{ htmlInput: { maxLength: 160 }, input: { startAdornment: <InputAdornment position="start"><SearchIcon/></InputAdornment> } }}/>
          <div className={styles.categories} role="group" aria-label="Catalog categories">
            {(['Product', 'Service'] as const).map(type => (
              <button type="button" key={type} aria-pressed={query.type === type} data-type={type} onClick={() => changeType(type)}>
                <span aria-hidden="true"/>{type === 'Product' ? 'Products' : 'Services'}
              </button>
            ))}
          </div>
        </> : null}
      </header>
      <div className={styles.body} aria-busy={listState === 'loading'}>
        {message && !unavailable ? <Alert severity="success" role="status" sx={{ mb: 2 }} onClose={() => setMessage('')}>{message}</Alert> : null}
        {listState === 'loading' ? <LoadingState label={`Loading ${label.toLowerCase()}…`}/> : null}
        {listState === 'retry' ? <Alert severity="error" action={<Button onClick={() => browse(query)}>Retry</Button>}>The catalog could not be loaded.</Alert> : null}
        {unavailable ? <Alert severity="error" action={<Button href="/dashboard">Back to Sell</Button>}>Catalog access changed. Open it again from your current shop.</Alert> : null}
        {listState === 'ready' && !list.items.length ? <EmptyState title={query.search.trim() ? 'No matching items' : 'No items in this category'}
          description={query.search.trim() ? 'Try another name or subtitle.' : 'Add an item to make it available in Sell.'} icon={<CatalogIcon/>} variant="workspace"/> : null}
        {listState === 'ready' && list.items.length > 0 ? <>
          <div className={cardStyles.grid} aria-label={label}>
            {list.items.map(item => <CatalogManagementCard key={item.id} item={item}
              onEdit={() => setDialog({ kind: 'item', item })} onArchive={() => setDialog({ kind: 'archive', item })}/>)}
          </div>
          {total > MANAGEMENT_PAGE_SIZE ? (
            <Stack direction="row" spacing={1.5} alignItems="center" justifyContent="center" sx={{ mt: 2 }}>
              <Button disabled={query.page === 1} onClick={() => browse({ ...query, page: query.page - 1 })}>Previous</Button>
              <span>Page {query.page} of {Math.ceil(total / MANAGEMENT_PAGE_SIZE)}</span>
              <Button disabled={query.page * MANAGEMENT_PAGE_SIZE >= total} onClick={() => browse({ ...query, page: query.page + 1 })}>Next</Button>
            </Stack>
          ) : null}
        </> : null}
      </div>
      {!unavailable && dialog?.kind === 'item' ? <CatalogItemEditor type={dialog.item?.type ?? query.type} item={dialog.item}
        rates={rates} pricesIncludeTax={pricesIncludeTax} onClose={close} onConflict={() => { close(); browse(query); }}
        onSave={async input => {
          const write = dialog.item
            ? { id: dialog.item.id, expectedVersion: dialog.item.version }
            : { requestId: dialog.requestId };
          const result = await saveCatalogItemAction(tenantId, input, write);
          if (result.outcome === 'accepted') refreshList(dialog.item ? 'Item updated.' : 'Item added.');
          if (result.outcome === 'forbidden') loseAccess();
          return result;
        }}/> : null}
      {!unavailable && dialog?.kind === 'archive' ? <ArchiveCatalogDialog name={dialog.item.name}
        onClose={close} onConflict={() => { close(); browse(query); }}
        onConfirm={async () => {
          const result = await archiveCatalogItemAction(tenantId, dialog.item.id, dialog.item.version);
          if (result.outcome === 'accepted') refreshList('Item archived.');
          if (result.outcome === 'forbidden') loseAccess();
          return result;
        }}/> : null}
      {!unavailable && dialog?.kind === 'tax' ? <TaxRatesDialog rates={rates} pricesIncludeTax={pricesIncludeTax} onClose={close}
        onCreate={async (name, rate) => {
          const result = await registerTaxRateAction(tenantId, name, rate);
          if (result.outcome === 'accepted') setRates(current => [...current, result.value]);
          if (result.outcome === 'forbidden') loseAccess();
          return result;
        }}/> : null}
    </section>
  );
}
