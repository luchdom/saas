'use client';

import { Button, Stack, Typography } from '@mui/material';
import { useState } from 'react';
import { ClientTagBadge } from '../../components/people/client-tag';
import { PersonArchiveDialog } from '../../components/people/person-archive-dialog';
import { PersonCard } from '../../components/people/person-card';
import { PersonEditor } from '../../components/people/person-editor';
import { PersonPickerRow, WalkInSaleChoice } from '../../components/people/person-picker-row';
import styles from '../../components/people/people.module.css';
import { SearchField } from '../../components/ui/search-field';
import type { ClientProfile, PersonInput, PersonKind, PersonProfile, StaffProfile } from '../../lib/people-contracts';

const exampleClient: ClientProfile = {
  id: '11111111-1111-4111-8111-111111111121', fullName: 'Marina Souza', tag: 'New', avatarColor: '#db2777',
  email: 'client@example.test', phone: null, version: 1
};

const exampleStaff: StaffProfile = {
  id: '11111111-1111-4111-8111-111111111122', fullName: 'Alex Santos', title: 'Service provider', avatarColor: '#2563eb',
  email: 'staff@example.test', phone: '+55 11 90000-0000', version: 1
};

type ExampleDialog = { kind: PersonKind; mode: 'add' | 'edit' | 'archive'; profile?: PersonProfile };

export function PeopleExamples() {
  const [people, setPeople] = useState<PersonProfile[]>([exampleClient, exampleStaff]);
  const [dialog, setDialog] = useState<ExampleDialog | null>(null);
  const [picked, setPicked] = useState<string | null>(null);
  const [search, setSearch] = useState('');
  const customerAttached = people.some(person => person.id === picked && 'tag' in person);
  const close = () => setDialog(null);

  function save(input: PersonInput, previous?: PersonProfile) {
    const profile = { ...input, id: previous?.id ?? crypto.randomUUID(), version: (previous?.version ?? 0) + 1 };
    setPeople(items => previous ? items.map(item => item.id === previous.id ? profile : item) : [...items, profile]);
    close();
    return profile;
  }

  return <>
    <Stack sx={{ maxWidth: 380, mb: 2 }}>
      <SearchField label="Search people" value={search} onChange={event => setSearch(event.target.value)} />
    </Stack>
    <Stack direction="row" spacing={1} useFlexGap flexWrap="wrap" sx={{ mb: 2 }}>
      <Button variant="contained" onClick={() => setDialog({kind: 'client', mode: 'add'})}>Add client</Button>
      <Button variant="outlined" onClick={() => setDialog({kind: 'staff', mode: 'add'})}>Add staff</Button>
    </Stack>
    <div className={styles.grid}>
      {people.filter(profile => profile.fullName.toLowerCase().includes(search.trim().toLowerCase())).map(profile => {
        const kind = 'tag' in profile ? 'client' : 'staff';
        return <PersonCard key={profile.id} kind={kind} person={profile}
          onEdit={() => setDialog({kind, mode: 'edit', profile})} onArchive={() => setDialog({kind, mode: 'archive', profile})}/>;
      })}
    </div>
    <Typography variant="h3" component="h3" sx={{ mt: 3, mb: 1 }}>Sale pickers</Typography>
    <Stack sx={{ maxWidth: 480 }}>
      {customerAttached ? <WalkInSaleChoice onSelect={() => setPicked(null)} /> : null}
      {people.map(person => <PersonPickerRow key={person.id} kind={'tag' in person ? 'client' : 'staff'}
        fullName={person.fullName} color={person.avatarColor}
        detail={'tag' in person ? <>{person.email} <ClientTagBadge tag={person.tag}/></> : person.title}
        selected={picked === person.id} onSelect={() => setPicked(person.id)}/>)}
    </Stack>
    {dialog && dialog.mode !== 'archive' ? <PersonEditor kind={dialog.kind} person={dialog.profile} onClose={close} onConflict={close}
      onSave={async input => ({ outcome: 'accepted', value: save(input, dialog.profile) })}/> : null}
    {dialog?.mode === 'archive' && dialog.profile ? <PersonArchiveDialog name={dialog.profile.fullName} kind={dialog.kind} onClose={close}
      onConflict={close} onConfirm={async () => {
        setPeople(items => items.filter(item => item.id !== dialog.profile?.id));
        close();
        return { outcome: 'accepted', value: null };
      }}/> : null}
  </>;
}
