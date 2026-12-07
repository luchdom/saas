'use client';

import { Alert, Button, InputAdornment, Stack } from '@mui/material';
import { usePathname } from 'next/navigation';
import { useCallback, useEffect, useRef, useState } from 'react';
import { PersonArchiveDialog } from '../../../components/people/person-archive-dialog';
import { PersonCard } from '../../../components/people/person-card';
import { PersonEditor } from '../../../components/people/person-editor';
import styles from '../../../components/people/people.module.css';
import { AddIcon, ClientsIcon, SearchIcon, StaffIcon } from '../../../components/pos-icons';
import { EmptyState } from '../../../components/ui/empty-state';
import { Field } from '../../../components/ui/field';
import { LoadingState } from '../../../components/ui/loading-state';
import {
  PEOPLE_PAGE_SIZE, PEOPLE_SEARCH_LIMIT, type PeoplePage, type PeopleQuery, type PersonKind, type PersonProfile
} from '../../../lib/people-contracts';
import { archivePersonProfileAction, loadPeopleDirectoryAction, savePersonProfileAction } from './actions';

type DirectoryDialog =
  | { kind: 'create'; requestId: string }
  | { kind: 'edit'; person: PersonProfile }
  | { kind: 'archive'; person: PersonProfile };
type ListStatus = 'ready' | 'loading' | 'retry' | 'forbidden';

export function PeopleDirectory({ kind, context, initial, canArchive }: Readonly<{
  kind: PersonKind;
  context: { tenantId: string; scope: string };
  initial: PeoplePage<PersonProfile>;
  canArchive: boolean;
}>) {
  const [query, setQuery] = useState<PeopleQuery>({ page: 1, search: '' });
  const [list, setList] = useState(initial);
  const [status, setStatus] = useState<ListStatus>('ready');
  const [dialog, setDialog] = useState<DirectoryDialog | null>(null);
  const [notice, setNotice] = useState('');
  const sequence = useRef(0);
  const currentQuery = useRef(query);
  const loading = useRef(false);
  const recheckQueued = useRef(false);
  const accessLost = useRef(false);
  const searchTimer = useRef<ReturnType<typeof setTimeout> | null>(null);
  const trigger = useRef<HTMLElement | null>(null);
  const add = useRef<HTMLButtonElement>(null);
  const search = useRef<HTMLInputElement>(null);
  const pathname = usePathname();
  const { tenantId, scope } = context;
  const staff = kind === 'staff';
  const heading = staff ? 'Staff' : 'Clients';
  const searchLabel = staff ? 'Search staff by name or title' : 'Search clients by name, email or phone';
  const count = list.pagination.totalCount;
  const itemName = staff ? 'team member' : 'client';
  const blocked = status === 'forbidden';

  const loseAccess = useCallback(() => {
    sequence.current++;
    if (searchTimer.current) clearTimeout(searchTimer.current);
    accessLost.current = true;
    loading.current = false;
    recheckQueued.current = false;
    currentQuery.current = { page: 1, search: '' };
    setList({ items: [], pagination: { page: 1, pageSize: PEOPLE_PAGE_SIZE, totalCount: 0 } });
    setQuery(currentQuery.current);
    setDialog(null);
    setNotice('');
    setStatus('forbidden');
  }, []);

  const browse = useCallback(function browse(next: PeopleQuery, debounce = false) {
    if (searchTimer.current) clearTimeout(searchTimer.current);
    const current = ++sequence.current;
    currentQuery.current = next;
    loading.current = true;
    setQuery(next);
    setStatus('loading');
    async function load() {
      try {
        const result = await loadPeopleDirectoryAction({ tenantId, scope }, kind, { ...next, search: next.search.trim() });
        if (current !== sequence.current) return;
        if (result.outcome === 'forbidden') {
          loseAccess();
        } else if (result.outcome === 'accepted') {
          const lastPage = Math.max(1, Math.ceil(result.value.pagination.totalCount / PEOPLE_PAGE_SIZE));
          if (next.page > lastPage) {
            browse({ ...next, page: lastPage });
            return;
          }
          setList(result.value);
          setStatus('ready');
        } else {
          setStatus('retry');
        }
      } catch {
        if (current === sequence.current) setStatus('retry');
      } finally {
        if (current === sequence.current) {
          loading.current = false;
          if (recheckQueued.current && !accessLost.current) {
            recheckQueued.current = false;
            browse(currentQuery.current);
          }
        }
      }
    }
    if (debounce) searchTimer.current = setTimeout(() => void load(), 230);
    else void load();
  }, [kind, loseAccess, scope, tenantId]);

  useEffect(() => {
    const activeRoute = kind === 'client' ? '/dashboard/clients' : '/dashboard/staff';
    if (pathname !== activeRoute) return;

    const recheck = () => {
      if (document.visibilityState !== 'visible' || accessLost.current) return;
      if (loading.current) recheckQueued.current = true;
      else browse(currentQuery.current);
    };
    recheck();
    window.addEventListener('focus', recheck);
    window.addEventListener('pageshow', recheck);
    document.addEventListener('visibilitychange', recheck);
    return () => {
      sequence.current++;
      loading.current = false;
      recheckQueued.current = false;
      if (searchTimer.current) clearTimeout(searchTimer.current);
      window.removeEventListener('focus', recheck);
      window.removeEventListener('pageshow', recheck);
      document.removeEventListener('visibilitychange', recheck);
    };
  }, [browse, kind, pathname]);

  function open(next: DirectoryDialog) {
    trigger.current = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    setDialog(next);
  }

  function close() {
    setDialog(null);
    requestAnimationFrame(() => {
      const focused = trigger.current?.isConnected ? trigger.current : add.current;
      focused?.focus();
    });
  }

  function reload(message?: string, focusTarget: HTMLElement | null = add.current) {
    trigger.current = focusTarget;
    close();
    if (message) setNotice(message);
    browse(query);
  }

  return <section className={styles.directory} aria-labelledby="people-directory-heading">
    <header className={styles.header}>
      <div className={styles.heading}>
        <div>
          <h1 id="people-directory-heading">{heading}</h1>
          {status === 'ready' ? <p>{count} {itemName}{count === 1 ? '' : 's'}</p> : null}
        </div>
        {!blocked ? <Button ref={add} variant="contained" startIcon={<AddIcon/>}
          onClick={() => open({ kind: 'create', requestId: crypto.randomUUID() })}>Add {kind}</Button> : null}
      </div>
      {!blocked ? <Field id="people-directory-search" inputRef={search} label={searchLabel} className={styles.search} type="search" size="small"
        value={query.search} onChange={event => browse({ search: event.target.value, page: 1 }, true)}
        slotProps={{ htmlInput: { maxLength: PEOPLE_SEARCH_LIMIT }, input: { startAdornment: <InputAdornment position="start"><SearchIcon/></InputAdornment> } }}/> : null}
    </header>
    <div className={styles.body} aria-busy={status === 'loading'}>
      {notice && !blocked ? <Alert severity="success" role="status" sx={{ mb: 2 }} onClose={() => setNotice('')}>{notice}</Alert> : null}
      {blocked ? <Alert severity="error" action={<Button href="/dashboard">Reopen Sell</Button>}>Directory access changed. Open it again from your current shop.</Alert> : null}
      {status === 'loading' ? <LoadingState label={`Loading ${heading.toLowerCase()}…`}/> : null}
      {status === 'retry' ? <Alert severity="error" action={<Button onClick={() => browse(query)}>Retry</Button>}>The directory could not be loaded.</Alert> : null}
      {status === 'ready' && list.items.length === 0 ? <EmptyState variant="workspace" icon={staff ? <StaffIcon/> : <ClientsIcon/>}
        title={staff ? 'No staff found' : 'No clients found'}
        description={query.search.trim() ? 'Try a different search.' : staff ? 'Add a team member to see them here.' : 'Add a client to see them here.'}/> : null}
      {status === 'ready' && list.items.length > 0 ? <>
        <div className={styles.grid}>
          {list.items.map(person => <PersonCard key={person.id} kind={kind} person={person}
            onEdit={() => open({ kind: 'edit', person })}
            onArchive={canArchive ? () => open({ kind: 'archive', person }) : undefined}/>)}
        </div>
        {count > PEOPLE_PAGE_SIZE ? <Stack component="nav" aria-label="Directory pages" direction="row" spacing={1} justifyContent="center" alignItems="center" sx={{ mt: 2 }}>
          <Button disabled={query.page === 1} onClick={() => browse({ ...query, page: query.page - 1 })}>Previous</Button>
          <span>Page {query.page} of {Math.ceil(count / PEOPLE_PAGE_SIZE)}</span>
          <Button disabled={query.page * PEOPLE_PAGE_SIZE >= count} onClick={() => browse({ ...query, page: query.page + 1 })}>Next</Button>
        </Stack> : null}
      </> : null}
    </div>
    {!blocked && (dialog?.kind === 'create' || dialog?.kind === 'edit') ? <PersonEditor kind={kind}
      person={dialog.kind === 'edit' ? dialog.person : undefined} onClose={close} onConflict={() => reload()}
      onArchive={dialog.kind === 'edit' && canArchive ? () => setDialog({ kind: 'archive', person: dialog.person }) : undefined}
      onSave={async input => {
        const write = dialog.kind === 'edit' ? { id: dialog.person.id, expectedVersion: dialog.person.version } : { requestId: dialog.requestId };
        const result = await savePersonProfileAction(context, kind, input, write);
        if (result.outcome === 'accepted') reload(dialog.kind === 'edit' ? 'Profile updated.' : 'Profile added.');
        if (result.outcome === 'forbidden') loseAccess();
        return result;
      }}/> : null}
    {!blocked && dialog?.kind === 'archive' ? <PersonArchiveDialog kind={kind} name={dialog.person.fullName} onClose={close} onConflict={() => reload()}
      onConfirm={async () => {
        const result = await archivePersonProfileAction(context, kind, dialog.person.id, dialog.person.version);
        if (result.outcome === 'accepted') reload('Profile archived.', search.current);
        if (result.outcome === 'forbidden') loseAccess();
        return result;
      }}/> : null}
  </section>;
}
