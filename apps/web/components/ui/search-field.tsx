import type { ComponentPropsWithRef } from 'react';
import { SearchIcon } from '../pos-icons';
import styles from './search-field.module.css';

export function SearchField({
  label, placeholder = label, className, ...input
}: Readonly<Omit<ComponentPropsWithRef<'input'>, 'type' | 'aria-label'> & { label: string }>) {
  return (
    <div className={[styles.search, className].filter(Boolean).join(' ')}>
      <SearchIcon aria-hidden="true" />
      <input {...input} type="search" aria-label={label} placeholder={placeholder} />
    </div>
  );
}
