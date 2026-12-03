'use client';

import { Tooltip } from '@mui/material';
import { ThemeIcon } from './pos-icons';
import { useThemeMode } from './theme-mode-provider';
import styles from './theme-mode-toggle.module.css';

interface ThemeModeToggleProps {
  variant?: 'icon' | 'segmented' | 'drawer';
}

export function ThemeModeToggle({ variant = 'icon' }: Readonly<ThemeModeToggleProps>) {
  const { mode, setMode, toggleMode } = useThemeMode();

  if (variant === 'segmented') {
    return (
      <div className={styles.segmented} role="group" aria-label="Appearance">
        {(['light', 'dark'] as const).map(option => (
          <button
            className={styles.segment}
            type="button"
            aria-pressed={mode === option}
            key={option}
            onClick={() => setMode(option)}>
            {option === 'light' ? 'Light' : 'Dark'}
          </button>
        ))}
      </div>
    );
  }

  if (variant === 'drawer') {
    return (
      <button className={styles.drawerButton} type="button" onClick={toggleMode} aria-label={`Switch to ${mode === 'light' ? 'dark' : 'light'} mode`}>
        <ThemeIcon aria-hidden="true" />
        <span>Appearance</span>
        <span className={styles.modeLabel}>{mode === 'light' ? 'Light' : 'Dark'}</span>
      </button>
    );
  }

  return (
    <Tooltip title={mode === 'light' ? 'Switch to dark mode' : 'Switch to light mode'}>
      <button className={styles.iconButton} type="button" onClick={toggleMode} aria-label="Toggle color mode">
        <ThemeIcon aria-hidden="true" />
      </button>
    </Tooltip>
  );
}
