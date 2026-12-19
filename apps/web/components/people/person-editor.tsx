'use client';

import { Alert, Box, Button, IconButton, Stack, ToggleButton, Typography } from '@mui/material';
import { useId, useRef, useState, type FormEvent } from 'react';
import {
  clientTags, PEOPLE_EMAIL_LIMIT, personColors, type ClientTag, type PeopleResult, type PersonColor, type PersonInput, type PersonKind, type PersonProfile
} from '../../lib/people-contracts';
import { CheckIcon } from '../pos-icons';
import { DialogCancelButton, DialogFrame } from '../ui/dialog-frame';
import { Field } from '../ui/field';
import styles from './people.module.css';

export function PersonEditor({ kind, person, onClose, onConflict, onArchive, onSave }: Readonly<{
  kind: PersonKind;
  person?: PersonProfile;
  onClose: () => void;
  onConflict: () => void;
  onArchive?: () => void;
  onSave: (input: PersonInput) => Promise<PeopleResult<PersonProfile>>;
}>) {
  const formId = useId();
  const form = useRef<HTMLFormElement>(null);
  const nameInput = useRef<HTMLInputElement>(null);
  const emailInput = useRef<HTMLInputElement>(null);
  const pendingRef = useRef(false);
  const [fullName, setFullName] = useState(person?.fullName ?? '');
  const [email, setEmail] = useState(person?.email ?? '');
  const [phone, setPhone] = useState(person?.phone ?? '');
  const [title, setTitle] = useState(person && 'title' in person ? person.title ?? '' : '');
  const [tag, setTag] = useState<ClientTag>(person && 'tag' in person ? person.tag : 'New');
  const [avatarColor, setColor] = useState<PersonColor>(person?.avatarColor ?? '#db2777');
  const [pending, setPending] = useState(false);
  const [conflict, setConflict] = useState(false);
  const [fields, setFields] = useState<Record<string, string>>({});
  const [failure, setFailure] = useState('');
  const noun = kind === 'staff' ? 'staff' : 'client';

  function showFields(errors: Record<string, string>) {
    setFields(errors);
    const order = ['fullName', 'title', 'email', 'phone', 'tag', 'avatarColor'];
    const first = order.find(key => errors[key]);
    if (!first) return;
    requestAnimationFrame(() => {
      const element = form.current?.querySelector(`[name="${first}"]`);
      if (element instanceof HTMLElement) element.focus();
    });
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (pendingRef.current || conflict) return;
    setFailure('');
    const errors: Record<string, string> = {};
    if (!fullName.trim()) errors.fullName = 'Enter a full name.';
    if (email.trim() && emailInput.current?.validity.typeMismatch) errors.email = 'Enter an email address.';
    if (Object.keys(errors).length) {
      showFields(errors);
      return;
    }
    pendingRef.current = true;
    setPending(true);
    setFields({});
    try {
      const contact = { fullName: fullName.trim(), email: email.trim() || null, phone: phone.trim() || null, avatarColor };
      const input = kind === 'client' ? { ...contact, tag } : { ...contact, title: title.trim() || null };
      const result = await onSave(input);
      if (result.outcome === 'invalid') {
        showFields(result.fields);
        const other = Object.entries(result.fields).filter(([key]) => key === 'requestId' || key === 'expectedVersion').map(([, error]) => error);
        setFailure(other.join(' ') || (Object.keys(result.fields).length ? '' : 'Check the details and try again.'));
      } else if (result.outcome === 'conflict' || result.outcome === 'missing') {
        setFailure(person ? 'This profile changed. Reload the directory before editing it again.' : 'This request already saved different details. Reload the directory before adding another profile.');
        setConflict(true);
      } else if (result.outcome !== 'accepted') {
        setFailure(result.outcome === 'forbidden' ? 'Directory access changed. Open the current shop and try again.' : 'The profile could not be saved. Try again.');
      }
    } catch {
      setFailure('The profile could not be saved. Try again.');
    } finally {
      setPending(false);
      pendingRef.current = false;
    }
  }

  const close = () => { if (!pendingRef.current) onClose(); };
  return <DialogFrame open compact stackActions title={`${person ? 'Edit' : 'Add'} ${noun}`} initialFocusRef={nameInput}
    subtitle={kind === 'client' ? 'Client profile' : 'Team member details'}
    closeLabel={`Close ${noun} editor`} onClose={close} closeDisabled={pending}
    actions={<>
      {onArchive && !conflict ? <Button variant="outlined" color="inherit" onClick={onArchive} disabled={pending}>Archive</Button> : null}
      <DialogCancelButton onClick={close} disabled={pending} />
      {conflict ? <Button variant="contained" onClick={onConflict}>Reload directory</Button> :
        <Button variant="contained" type="submit" form={formId} disabled={pending}>{pending ? 'Saving…' : person ? 'Save changes' : `Add ${noun}`}</Button>}
    </>}>
    <form ref={form} id={formId} className={styles.editor} onSubmit={submit} noValidate>
      {failure ? <Alert severity="error">{failure}</Alert> : null}
      <Field stacked id={`${formId}-name`} inputRef={nameInput} label="Full name" name="fullName" required
        value={fullName} disabled={pending} onChange={e => setFullName(e.target.value)}
        slotProps={{ htmlInput: { maxLength: 160, autoComplete: 'off' } }} error={!!fields.fullName} helperText={fields.fullName}/>
      {kind === 'staff' ? <Field stacked id={`${formId}-title`} label="Role / title" name="title"
        value={title} disabled={pending} onChange={e => setTitle(e.target.value)}
        slotProps={{ htmlInput: { maxLength: 160 } }} error={!!fields.title} helperText={fields.title}/> : null}
      <div className={styles.fieldsRow}>
        <Field stacked id={`${formId}-email`} inputRef={emailInput} label="Email" name="email" type="email"
          value={email} disabled={pending} onChange={e => setEmail(e.target.value)}
          slotProps={{ htmlInput: { maxLength: PEOPLE_EMAIL_LIMIT, autoComplete: 'off' } }} error={!!fields.email} helperText={fields.email}/>
        <Field stacked id={`${formId}-phone`} label="Phone" name="phone" type="tel"
          value={phone} disabled={pending} onChange={e => setPhone(e.target.value)}
          slotProps={{ htmlInput: { maxLength: 64, autoComplete: 'off' } }} error={!!fields.phone} helperText={fields.phone}/>
      </div>
      {kind === 'client' ? <Stack spacing={0.75} role="group" aria-label="Membership tag">
        <span className={styles.legend}>Membership tag</span>
        <div className={styles.choices}>
          {clientTags.map(value => <ToggleButton className={styles.tagChoice} key={value} value={value} name="tag" selected={tag === value} disabled={pending}
            onClick={() => setTag(value)}>{value}</ToggleButton>)}
        </div>
        {fields.tag ? <Typography color="error">{fields.tag}</Typography> : null}
      </Stack> : null}
      <Stack spacing={0.75} role="group" aria-label="Avatar color">
        <span className={styles.legend}>Avatar color</span>
        <Box className={styles.choices}>
          {(Object.entries(personColors) as [PersonColor, string][]).map(([color, label]) =>
            <IconButton className={styles.swatch} key={color} type="button" name="avatarColor" aria-label={label} title={label}
              aria-pressed={avatarColor === color} disabled={pending} disableRipple onClick={() => setColor(color)}>
              <span aria-hidden="true" style={{ backgroundColor: color, color: ['#16a34a', '#d97706', '#0891b2', '#db2777'].includes(color) ? '#111015' : '#fff' }}>
                {avatarColor === color ? <CheckIcon/> : null}
              </span>
            </IconButton>)}
        </Box>
        {fields.avatarColor ? <Typography color="error">{fields.avatarColor}</Typography> : null}
      </Stack>
    </form>
  </DialogFrame>;
}
