'use client';

import { IconButton, SvgIcon } from '@mui/material';
import type { PersonKind, PersonProfile } from '../../lib/people-contracts';
import { ClientTagBadge } from './client-tag';
import { PersonAvatar } from './person-avatar';
import styles from './people.module.css';

export function PersonCard({ person, kind, onEdit, onArchive }: Readonly<{
  person: PersonProfile;
  kind: PersonKind;
  onEdit: () => void;
  onArchive?: () => void;
}>) {
  const subtitle = 'title' in person ? person.title ?? 'Staff' : null;
  const distinguishing = person.email ?? person.phone ?? subtitle;
  const actionName = distinguishing ? `${person.fullName}, ${distinguishing}` : person.fullName;
  return <article className={styles.card} aria-label={person.fullName}>
    <div className={styles.cardTop}>
      <PersonAvatar fullName={person.fullName} color={person.avatarColor} kind={kind}/>
      <div className={styles.identity}>
        <h2>{person.fullName}</h2>
        {'tag' in person ? <ClientTagBadge tag={person.tag} className={styles.tag}/> : <p>{subtitle}</p>}
      </div>
      <div className={styles.actions}>
        <IconButton onClick={onEdit} aria-label={`Edit ${actionName}`} title="Edit">
          <SvgIcon viewBox="0 0 24 24" sx={{ fontSize: 18 }}><path d="m15 5 4 4M4 20l1-5L16 4a2.8 2.8 0 0 1 4 4L9 19l-5 1Z" stroke="currentColor" strokeWidth="1.8" fill="none"/></SvgIcon>
        </IconButton>
        {onArchive ? <IconButton onClick={onArchive} aria-label={`Archive ${actionName}`} title="Archive">
          <SvgIcon viewBox="0 0 24 24" sx={{ fontSize: 18 }}><path d="M3 4h18v4H3zM5 8v12h14V8M9 12h6" stroke="currentColor" strokeWidth="1.8" fill="none"/></SvgIcon>
        </IconButton> : null}
      </div>
    </div>
    <div className={styles.contacts}>
      <div className={styles.contact}>
        <SvgIcon viewBox="0 0 24 24"><path d="M3 5h18v14H3zM3 6l9 7 9-7" stroke="currentColor" strokeWidth="1.8" fill="none"/></SvgIcon>
        <span><span className={styles.visuallyHidden}>Email </span>{person.email ?? '—'}</span>
      </div>
      <div className={styles.contact}>
        <SvgIcon viewBox="0 0 24 24"><path d="M21 17v3a1 1 0 0 1-1 1 17 17 0 0 1-17-17 1 1 0 0 1 1-1h3l2 5-2 1a13 13 0 0 0 8 8l1-2 5 2Z" stroke="currentColor" strokeWidth="1.7" strokeLinejoin="round" fill="none"/></SvgIcon>
        <span><span className={styles.visuallyHidden}>Phone </span>{person.phone ?? '—'}</span>
      </div>
    </div>
  </article>;
}
