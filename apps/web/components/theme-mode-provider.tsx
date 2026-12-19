'use client';

import { createContext, useContext, useEffect, useMemo, useState } from 'react';
import { CssBaseline, ThemeProvider } from '@mui/material';
import { useColorScheme } from '@mui/material/styles';
import type { PaletteMode } from '@mui/material';
import { createAppTheme } from '../theme';

const storageKey = 'saas-color-mode';

interface ThemeModeContextValue {
  mode: PaletteMode;
  setMode: (mode: PaletteMode) => void;
  toggleMode: () => void;
}

const ThemeModeContext = createContext<ThemeModeContextValue | null>(null);

function ThemeModeBridge({
  children,
  initialMode,
  savedMode
}: Readonly<{ children: React.ReactNode; initialMode: PaletteMode; savedMode?: PaletteMode }>) {
  const { mode, setMode } = useColorScheme();
  const activeMode = mode === 'dark' || mode === 'light' ? mode : initialMode;
  const [reconciled, setReconciled] = useState(false);

  // Hosted sign-in runs on another origin and can only change the shared cookie.
  // Once MUI restores this origin's stored mode, adopt the cookie if they differ.
  useEffect(() => {
    if (reconciled || (mode !== 'dark' && mode !== 'light')) return;
    setReconciled(true);
    if (savedMode && savedMode !== mode) setMode(savedMode);
  }, [mode, reconciled, savedMode, setMode]);

  useEffect(() => {
    document.documentElement.dataset.auraColorMode = activeMode;
    if (!reconciled) return;
    document.cookie = `saas-color-mode=${activeMode}; path=/; max-age=31536000; samesite=lax`;
  }, [activeMode, reconciled]);

  return (
    <ThemeModeContext.Provider
      value={{
        mode: activeMode,
        setMode: nextMode => setMode(nextMode),
        toggleMode: () => setMode(activeMode === 'light' ? 'dark' : 'light')
      }}>
      {children}
    </ThemeModeContext.Provider>
  );
}

export function ThemeModeProvider({
  children,
  initialMode,
  savedMode
}: Readonly<{ children: React.ReactNode; initialMode: PaletteMode; savedMode?: PaletteMode }>) {
  const theme = useMemo(() => createAppTheme(initialMode), [initialMode]);

  return (
    <ThemeProvider
      theme={theme}
      defaultMode={initialMode}
      modeStorageKey={storageKey}
      disableTransitionOnChange>
      <CssBaseline />
      <ThemeModeBridge initialMode={initialMode} savedMode={savedMode}>{children}</ThemeModeBridge>
    </ThemeProvider>
  );
}

export function useThemeMode() {
  const context = useContext(ThemeModeContext);
  if (!context) throw new Error('useThemeMode must be used within ThemeModeProvider.');
  return context;
}
