import { Chip } from '@mui/material';
import type { ClientTag } from '../../lib/people-contracts';

const tagColors = { New: '#16a34a', Regular: '#2563eb', Member: '#7c3aed', VIP: '#d97706' };

export function ClientTagBadge({ tag, className }: Readonly<{ tag: ClientTag; className?: string }>) {
  return <Chip component="span" size="small" label={tag} className={className} sx={{
    height: 21, fontSize: 11, fontWeight: 700,
    bgcolor: `color-mix(in srgb, ${tagColors[tag]} 22%, var(--aura-surface))`
  }}/>;
}
