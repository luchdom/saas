'use client';

import { createContext, useContext, useEffect, useMemo } from 'react';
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
  initialMode
}: Readonly<{ children: React.ReactNode; initialMode: PaletteMode }>) {
  const { mode, setMode } = useColorScheme();
  const activeMode = mode === 'dark' || mode === 'light' ? mode : initialMode;

  useEffect(() => {
    document.cookie = `saas-color-mode=${activeMode}; path=/; max-age=31536000; samesite=lax`;
    document.documentElement.dataset.auraColorMode = activeMode;
  }, [activeMode]);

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
  initialMode
}: Readonly<{ children: React.ReactNode; initialMode: PaletteMode }>) {
  const theme = useMemo(() => createAppTheme(initialMode), [initialMode]);

  return (
    <ThemeProvider
      theme={theme}
      defaultMode={initialMode}
      modeStorageKey={storageKey}
      disableTransitionOnChange>
      <CssBaseline />
      <ThemeModeBridge initialMode={initialMode}>{children}</ThemeModeBridge>
    </ThemeProvider>
  );
}

export function useThemeMode() {
  const context = useContext(ThemeModeContext);
  if (!context) throw new Error('useThemeMode must be used within ThemeModeProvider.');
  return context;
}
