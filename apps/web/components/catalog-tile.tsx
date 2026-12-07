import type { SVGProps } from 'react';
import { isCatalogIcon, isCatalogTileColor, type CatalogIconKey } from '../lib/catalog-management-contracts';
import { CatalogIcon, ScheduleIcon } from './pos-icons';

const paths: Partial<Record<CatalogIconKey, string>> = {
  gift: 'M3 8h18v4H3zM5 12v9h14v-9M12 8v13M12 8H8a2.5 2.5 0 1 1 0-5c3 0 4 5 4 5Zm0 0h4a2.5 2.5 0 1 0 0-5c-3 0-4 5-4 5Z',
  bottle: 'M9 2h6M10 2v6l-4 4v8a2 2 0 0 0 2 2h8a2 2 0 0 0 2-2v-8l-4-4V2M6 13h12',
  brush: 'M15 5c1-2 4-3 5-1 1 1 0 3-2 5l-5 5-3-3 5-6Zm-5 6c-3-1-6 2-6 4s-1 3-2 4c6 1 9-1 10-5',
  scissors: 'M6 6a3 3 0 1 0 0 .1ZM6 18a3 3 0 1 0 0 .1ZM8 8l12 12M8 16 20 4',
  sparkles: 'M12 2 14 8l6 2-6 2-2 6-2-6-6-2 6-2 2-6ZM19 13l1 3 3 1-3 1-1 3-1-3-3-1 3-1 1-3Z'
};

export function CatalogTileIcon({ icon, ...props }: SVGProps<SVGSVGElement> & { icon: CatalogIconKey }) {
  if (icon === 'product') return <CatalogIcon {...props} />;
  if (icon === 'service') return <ScheduleIcon {...props} />;
  return <svg aria-hidden="true" focusable="false" width="1em" height="1em" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round" {...props}><path d={paths[icon]} /></svg>;
}

export function CatalogTile({ icon, color, type, className }: Readonly<{ icon?: string | null; color?: string | null; type: string; className?: string }>) {
  const defaultIcon = type === 'Service' ? 'service' : type === 'GiftCard' ? 'gift' : 'product';
  const defaultColor = type === 'Service' ? '#fce7f3' : type === 'GiftCard' ? '#fef3c7' : '#e0f2fe';
  return (
    <span aria-hidden="true" className={className} style={{ backgroundColor: isCatalogTileColor(color) ? color : defaultColor, color: '#232833' }}>
      <CatalogTileIcon icon={isCatalogIcon(icon) ? icon : defaultIcon} />
    </span>
  );
}
