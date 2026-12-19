'use client';

import { ButtonBase } from '@mui/material';
import type { ReactNode } from 'react';
import type { PersonKind } from '../../lib/people-contracts';
import { CheckIcon, ProfileIcon } from '../pos-icons';
import { PersonAvatar } from './person-avatar';
import styles from './people.module.css';

function PickerRow({ label, leading, detail, selected, disabled, onSelect }: Readonly<{
  label: string; leading: ReactNode; detail?: ReactNode; selected?: boolean; disabled?: boolean; onSelect: () => void
}>) {
  return <ButtonBase className={styles.pickerRow} aria-pressed={selected} disabled={disabled} onClick={onSelect}>
    {leading}
    <span className={styles.pickerText}><strong>{label}</strong>{detail ? <span>{detail}</span> : null}</span>
    {selected ? <CheckIcon className={styles.pickerCheck}/> : null}
  </ButtonBase>;
}

export function PersonPickerRow({ fullName, color, kind, detail, selected = false, disabled = false, onSelect }: Readonly<{
  fullName: string; color: string; kind: PersonKind; detail?: ReactNode; selected?: boolean; disabled?: boolean; onSelect: () => void
}>) {
  return <PickerRow
    label={fullName}
    leading={<PersonAvatar fullName={fullName} color={color} kind={kind} size={36} />}
    detail={detail}
    selected={selected}
    disabled={disabled}
    onSelect={onSelect}
  />;
}

export function WalkInSaleChoice({ disabled, onSelect }: Readonly<{ disabled?: boolean; onSelect: () => void }>) {
  return <PickerRow
    label="Walk-in sale"
    detail="Continue without a customer"
    leading={<span className={styles.walkInIcon} aria-hidden="true"><ProfileIcon /></span>}
    disabled={disabled}
    onSelect={onSelect}
  />;
}
