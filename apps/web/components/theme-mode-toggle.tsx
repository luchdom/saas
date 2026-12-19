'use client';

import { Tooltip } from '@mui/material';
import { ThemeIcon } from './pos-icons';
import { useThemeMode } from './theme-mode-provider';
import { SegmentedControl } from './ui/segmented-control';
import styles from './theme-mode-toggle.module.css';

interface ThemeModeToggleProps {
  variant?: 'icon' | 'segmented' | 'drawer';
  className?: string;
}

export function ThemeModeToggle({ variant = 'icon', className }: Readonly<ThemeModeToggleProps>) {
  const { mode, setMode, toggleMode } = useThemeMode();

  if (variant === 'segmented') {
    return (
      <SegmentedControl
        label="Theme"
        value={mode}
        options={[{ value: 'light', label: 'Light' }, { value: 'dark', label: 'Dark' }]}
        onChange={setMode}
      />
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
      <button className={className ?? styles.iconButton} type="button" onClick={toggleMode} aria-label="Toggle color mode">
        <ThemeIcon aria-hidden="true" />
      </button>
    </Tooltip>
  );
}
