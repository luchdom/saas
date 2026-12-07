'use client';

import { IconButton } from '@mui/material';
import { formatBrl, type ManagedItem } from '../lib/catalog-management-contracts';
import { CatalogTile } from './catalog-tile';
import styles from './catalog-management.module.css';

export function CatalogManagementCard({ item, disabled, onEdit, onArchive }: Readonly<{
  item: ManagedItem; disabled?: boolean; onEdit: () => void; onArchive: () => void
}>) {
  const subtitle = item.type === 'Product'
    ? [item.brand, item.stockQuantity == null ? null : `${item.stockQuantity} in stock`].filter(Boolean).join(' · ')
    : item.durationMinutes == null ? null : `${item.durationMinutes} min`;
  return (
    <article className={styles.card} aria-label={item.name}>
      <div className={styles.cardTop}>
        <CatalogTile className={styles.tile} type={item.type} icon={item.icon} color={item.tileColor}/>
        <div className={styles.cardIdentity}>
          <h2>{item.name}</h2>
          {subtitle ? <p>{subtitle}</p> : null}
        </div>
        <div className={styles.cardActions}>
          <IconButton onClick={onEdit} disabled={disabled} aria-label={`Edit ${item.name}`} title="Edit">
            <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" strokeWidth="1.8" aria-hidden="true"><path d="m15 5 4 4M4 20l1-5L16 4a2.8 2.8 0 0 1 4 4L9 19l-5 1Z"/></svg>
          </IconButton>
          <IconButton onClick={onArchive} disabled={disabled} aria-label={`Archive ${item.name}`} title="Archive">
            <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" strokeWidth="1.8" aria-hidden="true"><path d="M3 4h18v4H3zM5 8v12h14V8M9 12h6"/></svg>
          </IconButton>
        </div>
      </div>
      <div className={styles.cardBottom}>
        <strong>{item.payablePrice == null ? 'Price unavailable' : formatBrl(item.payablePrice)}</strong>
        {item.type === 'Service' ? <span className={styles.serviceBadge}>Service</span> : null}
      </div>
    </article>
  );
}
