'use client';

import { Box, ButtonBase, Typography } from '@mui/material';
import type { TypographyProps } from '@mui/material';
import { useEffect, useRef, useState } from 'react';
import { BarcodeIcon, CatalogIcon, ClientsIcon, ReportsIcon, ScheduleIcon, SearchIcon, SellIcon, StaffIcon } from '../../../components/pos-icons';
import { useThemeMode } from '../../../components/theme-mode-provider';
import { auraRadii } from '../../../theme';
import landingStyles from '../../landing.module.css';
import styles from '../catalogue.module.css';
import { Specimen } from './specimen';

const swatchGroups = [
  {
    label: 'Surfaces & borders',
    tokens: [
      ['Background', '--aura-bg'], ['Background alt', '--bg-alt'], ['Surface', '--aura-surface'],
      ['Surface 2', '--aura-surface-2'], ['Surface 3', '--aura-surface-3'],
      ['Border', '--aura-border'], ['Border strong', '--aura-border-strong']
    ]
  },
  {
    label: 'Text',
    tokens: [
      ['Primary text', '--aura-text'], ['Secondary text', '--aura-text-2'], ['Tertiary text', '--aura-text-3']
    ]
  },
  {
    label: 'Brand & semantic',
    tokens: [
      ['Brand', '--aura-brand'], ['Brand hover', '--aura-brand-600'], ['Brand tint', '--aura-brand-tint'],
      ['Accent', '--accent'], ['Success', '--aura-success'], ['Success tint', '--aura-success-tint'],
      ['Danger', '--aura-danger'], ['Warning', '--aura-warning']
    ]
  }
] as const;

export function ColorExamples() {
  const { mode } = useThemeMode();
  const landingTokens = useRef<HTMLSpanElement>(null);
  const [values, setValues] = useState<Record<string, string>>({});
  const [copyStatus, setCopyStatus] = useState('');

  useEffect(() => {
    const frame = requestAnimationFrame(() => {
      if (!landingTokens.current) return;
      const landing = getComputedStyle(landingTokens.current);
      const aura = getComputedStyle(document.documentElement);
      setValues(Object.fromEntries(swatchGroups.flatMap(group => group.tokens.map(([, token]) => [
        token,
        (token.startsWith('--aura-') ? aura : landing).getPropertyValue(token).trim()
      ]))));
    });
    return () => cancelAnimationFrame(frame);
  }, [mode]);

  async function copy(value: string) {
    try {
      await navigator.clipboard.writeText(value);
      setCopyStatus(`Copied ${value}`);
    } catch {
      setCopyStatus(`Clipboard unavailable. Select and copy ${value} from the swatch.`);
    }
  }

  return (
    <>
      <p className={styles.description}>Select a swatch to copy its value for the current theme.</p>
      <span className={landingStyles.page} ref={landingTokens} hidden />
      {swatchGroups.map(({ label, tokens }) => (
        <div key={label}>
          <h3 className={styles.subheading}>{label}</h3>
          <div className={styles.swatches}>
            {tokens.map(([name, token]) => (
              <ButtonBase
                key={token}
                className={styles.swatch}
                aria-label={`Copy ${name} color`}
                disabled={!values[token]}
                onClick={() => void copy(values[token])}>
                <span className={styles.swatchColor} style={{ background: values[token] }} aria-hidden="true" />
                <span className={styles.swatchInfo}>
                  <strong>{name}</strong>
                  <code>{token}</code>
                  <code>{values[token]}</code>
                </span>
              </ButtonBase>
            ))}
          </div>
        </div>
      ))}
      <p className={styles.copyStatus} role="status">{copyStatus}</p>
    </>
  );
}

const radii = [
  ['Small', '--aura-radius-small', auraRadii.small],
  ['Default', '--aura-radius', auraRadii.default],
  ['Large', '--aura-radius-large', auraRadii.large],
  ['Pill', '--aura-radius-pill', auraRadii.pill]
] as const;

export function RadiusExamples() {
  return (
    <Specimen>
      {radii.map(([label, token, value]) => (
        <figure className={styles.tokenSample} key={token}>
          <div className={styles.radiusSample} style={{ borderRadius: `var(${token})` }} aria-hidden="true" />
          <figcaption><strong>{label}</strong><code>{value}px</code></figcaption>
        </figure>
      ))}
    </Specimen>
  );
}

const elevations = [
  ['Small', '--aura-shadow-small', 'Resting cards'],
  ['Medium', '--aura-shadow-medium', 'Hover lift'],
  ['Large', '--aura-shadow-large', 'Dialogs and toasts'],
  ['Extra large', '--shadow-xl', 'Marketing preview']
] as const;

export function ElevationExamples() {
  return (
    <Specimen>
      {elevations.map(([label, token, usage]) => (
        <figure className={styles.tokenSample} key={token}>
          <div
            className={token === '--shadow-xl' ? `${landingStyles.page} ${styles.shadowSample}` : styles.shadowSample}
            style={{ boxShadow: `var(${token})` }}
            aria-hidden="true"
          />
          <figcaption><strong>{label}</strong><small>{usage}</small></figcaption>
        </figure>
      ))}
    </Specimen>
  );
}

const typeRamp: readonly {
  text: string;
  sample: string;
  variant?: TypographyProps['variant'];
  weight?: number;
  size?: number;
  muted?: boolean;
}[] = [
  { text: 'Page title', sample: '30 / 840', variant: 'h1' },
  { text: 'Section heading', sample: '21 / 780', variant: 'h2' },
  { text: 'Emphasis / price', sample: '15.5 / 700', size: 15.5, weight: 700 },
  { text: 'Body strong / labels', sample: '14 / 650', weight: 650 },
  { text: 'Body text', sample: '14 / 400', variant: 'body1' },
  { text: 'Metadata and captions', sample: '12 / 400', variant: 'body2', muted: true },
  { text: 'Overline label', sample: '11 / 700', variant: 'overline', muted: true }
];

const icons = [
  ['Sell', SellIcon], ['Schedule', ScheduleIcon], ['Clients', ClientsIcon], ['Staff', StaffIcon],
  ['Catalog', CatalogIcon], ['Reports', ReportsIcon], ['Search', SearchIcon], ['Barcode', BarcodeIcon]
] as const;

export function TypeExamples() {
  return (
    <>
      <Specimen>
        <div className={styles.typeList}>
          {typeRamp.map(({ text, sample, variant, weight, size, muted }) => (
            <div className={styles.typeRow} key={text}>
              <Typography component="span" variant={variant} fontWeight={weight} fontSize={size} color={muted ? 'text.tertiary' : undefined}>
                {text}
              </Typography>
              <code>{sample}</code>
            </div>
          ))}
        </div>
      </Specimen>
      <Specimen title="Spacing">
        {[0.5, 1, 1.5, 2, 3, 4].map(step => (
          <figure className={styles.tokenSample} key={step}>
            <Box aria-hidden="true" sx={{ width: theme => theme.spacing(step), height: 20, bgcolor: 'brandTint', border: '1px solid', borderColor: 'primary.main', borderRadius: 0.5 }} />
            <Typography component="figcaption" variant="body2">{step * 8} px</Typography>
          </figure>
        ))}
      </Specimen>
      <Specimen title="POS icons">
        {icons.map(([name, Icon]) => (
          <figure className={styles.tokenSample} key={name}>
            <Icon width="22" height="22" />
            <Typography component="figcaption" variant="body2">{name}</Typography>
          </figure>
        ))}
      </Specimen>
    </>
  );
}
