'use client';

import { ButtonBase } from '@mui/material';
import type { ReactNode } from 'react';
import type { PersonKind } from '../../lib/people-contracts';
import { CheckIcon } from '../pos-icons';
import { PersonAvatar } from './person-avatar';
import styles from './people.module.css';

export function PersonPickerRow({ fullName, color, kind, detail, selected = false, disabled = false, onSelect }: Readonly<{
  fullName: string; color: string; kind: PersonKind; detail?: ReactNode; selected?: boolean; disabled?: boolean; onSelect: () => void
}>) {
  return <ButtonBase className={styles.pickerRow} aria-pressed={selected} disabled={disabled} onClick={onSelect}>
    <PersonAvatar fullName={fullName} color={color} kind={kind} size={36}/>
    <span className={styles.pickerText}><strong>{fullName}</strong>{detail ? <span>{detail}</span> : null}</span>
    {selected ? <CheckIcon className={styles.pickerCheck}/> : null}
  </ButtonBase>;
}
