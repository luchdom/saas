'use client';

import { Alert, Button } from '@mui/material';
import { useEffect, useRef, useState } from 'react';
import { loadSellPeopleChoices, selectSellPerson, type SellPersonChoice } from '../app/(workspace)/sell/sell-people-actions';
import type { PeopleQuery } from '../lib/people-contracts';
import { ClientTagBadge } from './people/client-tag';
import { PersonPickerRow, WalkInSaleChoice } from './people/person-picker-row';
import { DialogFrame } from './ui/dialog-frame';
import { LoadingState } from './ui/loading-state';
import { SearchField } from './ui/search-field';
import styles from './sell-catalog.module.css';

export type SellPicker = 'client' | 'staff' | 'tip';
const firstPage: PeopleQuery = { search: '', page: 1 };

export function SellPersonPicker({
  kind, tenantId, workspaceScope, currentId, onPick, onRemove, onClose, onAccessLost, saving, feedback
}: Readonly<{
  kind: SellPicker;
  tenantId: string;
  workspaceScope: string;
  currentId: string | null;
  onPick: (choice: SellPersonChoice) => void;
  onRemove: () => void;
  onClose: () => void;
  onAccessLost: () => void;
  saving?: boolean;
  feedback?: React.ReactNode;
}>) {
  const [query, setQuery] = useState(firstPage);
  const [loaded, setLoaded] = useState<{ query: PeopleQuery; result: Awaited<ReturnType<typeof loadSellPeopleChoices>> } | null>(null);
  const [selectionError, setSelectionError] = useState('');
  const [pending, setPending] = useState(false);
  const picking = useRef(false);
  const alive = useRef(false);
  const searchRef = useRef<HTMLInputElement>(null);
  const isClient = kind === 'client';
  const directory = isClient ? 'client' : 'staff';
  const title = isClient ? 'Select customer' : kind === 'tip' ? 'Attribute tip to' : 'Assign provider';
  const subtitle = isClient ? 'Attach a client to this sale' : kind === 'tip' ? 'Who earned this tip?' : 'Who is performing this service?';
  const searchLabel = isClient ? 'Search customers' : 'Search staff';
  const result = loaded?.query === query ? loaded.result : null;

  useEffect(() => {
    alive.current = true;
    return () => { alive.current = false; };
  }, []);

  useEffect(() => {
    let cancelled = false;
    const timer = window.setTimeout(async () => {
      const request = await loadSellPeopleChoices({ tenantId, scope: workspaceScope }, directory, query)
        .catch(() => ({ outcome: 'retry' } as const));
      if (cancelled) return;
      setLoaded({ query, result: request });
    }, query.search ? 250 : 0);
    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
  }, [directory, query, tenantId, workspaceScope]);

  useEffect(() => {
    if (result?.outcome === 'forbidden') onAccessLost();
  }, [onAccessLost, result]);

  async function select(id: string) {
    if (picking.current || saving) return;
    picking.current = true;
    setPending(true);
    setSelectionError('');
    const selected = await selectSellPerson({ tenantId, scope: workspaceScope }, directory, id)
      .catch(() => ({ outcome: 'retry' } as const));
    if (!alive.current) return;
    picking.current = false;
    setPending(false);
    if (selected.outcome === 'accepted') {
      onPick(selected.value);
    } else if (selected.outcome === 'forbidden') {
      onAccessLost();
    } else if (selected.outcome === 'missing') {
      setSelectionError(isClient ? 'This customer is no longer available.' : 'This staff member is no longer available.');
      setQuery({ ...query });
    } else {
      setSelectionError('Couldn’t verify this profile. Try selecting it again.');
    }
  }

  const page = result?.outcome === 'accepted' ? result.value.page : null;
  return <DialogFrame open compact title={title} subtitle={subtitle} onClose={onClose} initialFocusRef={searchRef}>
    <SearchField
      ref={searchRef}
      label={searchLabel}
      placeholder={isClient ? 'Search by name or email…' : 'Search by name or title…'}
      value={query.search}
      maxLength={160}
      disabled={pending || saving}
      onChange={event => {
        setSelectionError('');
        setQuery({ search: event.target.value, page: 1 });
      }}
    />
    {currentId ? (isClient ? (
      <div className={styles.pickerWalkIn}>
        <WalkInSaleChoice disabled={pending || saving} onSelect={onRemove} />
      </div>
    ) : (
      <Button color="error" className={styles.removeCustomer} disabled={pending || saving} onClick={onRemove}>
        {kind === 'tip' ? 'Remove tip recipient' : 'Remove provider'}
      </Button>
    )) : null}
    {feedback}
    {selectionError ? <Alert severity="warning">{selectionError}</Alert> : null}
    {!result ? <LoadingState label={isClient ? 'Loading customers' : 'Loading staff'} /> : null}
    {result && !page && result.outcome !== 'forbidden' ? <Alert severity="error" action={<Button onClick={() => setQuery({ ...query })}>Try again</Button>}>
      {isClient ? 'Couldn’t load customers.' : 'Couldn’t load staff.'}
    </Alert> : null}
    <div className={styles.peopleChoices} aria-busy={pending || saving || !result}>
      {page?.items.length === 0 ? <p role="status" className={styles.pickerEmpty}>{isClient ? 'No customers found.' : 'No staff found.'}</p> : null}
      {page?.items.map(person => <PersonPickerRow
        key={person.id}
        fullName={person.fullName}
        color={person.avatarColor}
        kind={directory}
        selected={currentId === person.id}
        disabled={pending || saving}
        detail={'tag' in person ? <>
          {person.email ? <span>{person.email}</span> : null}
          <ClientTagBadge tag={person.tag} />
        </> : person.title || 'Staff'}
        onSelect={() => { void select(person.id); }}
      />)}
    </div>
    {page && (page.pagination.totalCount > page.pagination.pageSize || query.page > 1)
      ? <nav className={styles.pagination} aria-label={isClient ? 'Customer pages' : 'Staff choice pages'}>
        <Button disabled={pending || query.page <= 1} onClick={() => setQuery({ ...query, page: query.page - 1 })}>Previous</Button>
        <span>Page {query.page}</span>
        <Button disabled={pending || query.page * page.pagination.pageSize >= page.pagination.totalCount}
          onClick={() => setQuery({ ...query, page: query.page + 1 })}>Next</Button>
      </nav>
      : null}
  </DialogFrame>;
}
