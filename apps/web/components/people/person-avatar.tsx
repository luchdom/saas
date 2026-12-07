import { personInitials } from '../../lib/identity-presentation';
import { isPersonColor, type PersonKind } from '../../lib/people-contracts';

export function PersonAvatar({ fullName, color, kind, size = 48 }: Readonly<{
  fullName: string;
  color: string;
  kind: PersonKind;
  size?: number;
}>) {
  const tint = isPersonColor(color) ? color : '#4f46e5';
  const warm = tint === '#16a34a' || tint === '#d97706' || tint === '#0891b2' || tint === '#db2777';
  const background = kind === 'client' ? `color-mix(in srgb, ${tint} 20%, var(--aura-surface))` : tint;
  const foreground = kind === 'client' ? 'var(--aura-text)' : warm ? '#111015' : '#ffffff';
  return <span aria-hidden="true" style={{
    display: 'inline-grid', flexShrink: 0, placeItems: 'center', width: size, height: size, borderRadius: '50%',
    background, color: foreground, fontSize: size * 0.35, fontWeight: 750
  }}>{personInitials(fullName)}</span>;
}
