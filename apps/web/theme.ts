'use client';

import { createTheme } from '@mui/material/styles';
import type { PaletteMode, Shadows } from '@mui/material';

export const auraRadii = {
  small: 10,
  default: 14,
  large: 20,
  pill: 999
} as const;

export const auraBusinessColors = {
  violet: '#6c4bf6',
  cyan: '#0e7490',
  rose: '#be185d',
  green: '#15803d',
  orange: '#c2410c',
  blue: '#1d4ed8'
} as const;

export const auraOnStrong = '#ffffff';

export const auraColorSchemes = {
  light: {
    background: '#f4f5f7',
    surface: '#ffffff',
    surface2: '#fafbfc',
    surface3: '#f0f2f5',
    border: '#e3e6eb',
    borderStrong: '#d2d7de',
    text: '#16191d',
    text2: '#5b6270',
    text3: '#666e7e',
    brand: '#6c4bf6',
    brand600: '#5a37e8',
    brandTint: '#efeafe',
    success: '#17a673',
    successTint: '#e4f6ee',
    danger: '#e5484d',
    warning: '#e8971e'
  },
  dark: {
    background: '#0f1115',
    surface: '#171a21',
    surface2: '#1c2028',
    surface3: '#232833',
    border: '#2a2f3a',
    borderStrong: '#363c49',
    text: '#eef1f6',
    text2: '#a6adbb',
    text3: '#8f97a7',
    brand: '#8b6dff',
    brand600: '#7a58ff',
    brandTint: '#241d45',
    success: '#2dd48f',
    successTint: '#10362a',
    danger: '#ff6166',
    warning: '#e8971e'
  }
} as const;

export const auraShadows = {
  light: {
    small: '0 1px 2px rgba(16,25,45,.06), 0 1px 3px rgba(16,25,45,.05)',
    medium: '0 4px 12px rgba(16,25,45,.08), 0 2px 4px rgba(16,25,45,.04)',
    large: '0 18px 50px rgba(16,25,45,.18)'
  },
  dark: {
    small: '0 1px 2px rgba(0,0,0,.4)',
    medium: '0 6px 18px rgba(0,0,0,.45)',
    large: '0 22px 60px rgba(0,0,0,.6)'
  }
} as const;

type AuraThemeValues = {
  radii: typeof auraRadii;
  shadows: (typeof auraShadows)[PaletteMode];
};

declare module '@mui/material/styles' {
  interface TypeBackground {
    surface2: string;
    surface3: string;
  }

  interface TypeText {
    tertiary: string;
  }

  interface Palette {
    borderStrong: string;
    brandTint: string;
    successTint: string;
    shadowSmall: string;
    shadowMedium: string;
    shadowLarge: string;
  }

  interface PaletteOptions {
    borderStrong?: string;
    brandTint?: string;
    successTint?: string;
    shadowSmall?: string;
    shadowMedium?: string;
    shadowLarge?: string;
  }

  interface Theme {
    aura: AuraThemeValues;
  }

  interface ThemeOptions {
    aura?: AuraThemeValues;
  }
}

function createAuraPalette(mode: PaletteMode) {
  const colors = auraColorSchemes[mode];
  const shadows = auraShadows[mode];
  return {
    mode,
    primary: {
      main: colors.brand,
      dark: colors.brand600,
      contrastText: mode === 'dark' ? '#000000' : '#ffffff'
    },
    background: {
      default: colors.background,
      paper: colors.surface,
      surface2: colors.surface2,
      surface3: colors.surface3
    },
    text: {
      primary: colors.text,
      secondary: colors.text2,
      tertiary: colors.text3
    },
    divider: colors.border,
    borderStrong: colors.borderStrong,
    brandTint: colors.brandTint,
    successTint: colors.successTint,
    shadowSmall: shadows.small,
    shadowMedium: shadows.medium,
    shadowLarge: shadows.large,
    success: { main: colors.success },
    warning: { main: colors.warning },
    error: { main: colors.danger }
  };
}

function createMuiShadows(mode: PaletteMode) {
  const shadows = Array.from({ length: 25 }, () => 'none') as Shadows;
  shadows[1] = auraShadows[mode].small;
  shadows[2] = auraShadows[mode].medium;
  shadows[3] = auraShadows[mode].large;
  return shadows;
}

export function createAppTheme(mode: PaletteMode) {
  const activeShadows = auraShadows[mode];

  return createTheme({
    cssVariables: {
      cssVarPrefix: 'aura',
      colorSchemeSelector: 'data'
    },
    defaultColorScheme: mode,
    colorSchemes: {
      light: { palette: createAuraPalette('light') },
      dark: { palette: createAuraPalette('dark') }
    },
    aura: {
      radii: auraRadii,
      shadows: activeShadows
    },
    shadows: createMuiShadows(mode),
    shape: {
      borderRadius: auraRadii.default
    },
    typography: {
      fontFamily: 'var(--font-inter), "Inter", -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif',
      fontSize: 14,
      h1: {
        fontSize: '30px',
        fontWeight: 840,
        letterSpacing: '-0.025em',
        lineHeight: 1.15
      },
      h2: {
        fontSize: '21px',
        fontWeight: 780,
        letterSpacing: '-0.02em',
        lineHeight: 1.25
      },
      h3: {
        fontSize: '21px',
        fontWeight: 780,
        letterSpacing: '-0.02em',
        lineHeight: 1.25
      },
      h4: { fontWeight: 780 },
      h5: { fontWeight: 780 },
      h6: { fontWeight: 700 },
      body1: { fontSize: '14px', fontWeight: 400 },
      body2: { fontSize: '12px', fontWeight: 400 },
      button: { fontSize: '14px', fontWeight: 700, textTransform: 'none' },
      overline: {
        fontSize: '11px',
        fontWeight: 700,
        letterSpacing: '0.06em',
        lineHeight: 1.5,
        textTransform: 'uppercase'
      }
    },
    components: {
      MuiCssBaseline: {
        styleOverrides: {
          ':root': {
            colorScheme: mode,
            '--aura-bg': 'var(--aura-palette-background-default)',
            '--aura-surface': 'var(--aura-palette-background-paper)',
            '--aura-surface-2': 'var(--aura-palette-background-surface2)',
            '--aura-surface-3': 'var(--aura-palette-background-surface3)',
            '--aura-border': 'var(--aura-palette-divider)',
            '--aura-border-strong': 'var(--aura-palette-borderStrong)',
            '--aura-text': 'var(--aura-palette-text-primary)',
            '--aura-text-2': 'var(--aura-palette-text-secondary)',
            '--aura-text-3': 'var(--aura-palette-text-tertiary)',
            '--aura-brand': 'var(--aura-palette-primary-main)',
            '--aura-brand-600': 'var(--aura-palette-primary-dark)',
            '--aura-brand-tint': 'var(--aura-palette-brandTint)',
            '--aura-success': 'var(--aura-palette-success-main)',
            '--aura-success-tint': 'var(--aura-palette-successTint)',
            '--aura-danger': 'var(--aura-palette-error-main)',
            '--aura-warning': 'var(--aura-palette-warning-main)',
            '--aura-business-violet': auraBusinessColors.violet,
            '--aura-business-cyan': auraBusinessColors.cyan,
            '--aura-business-rose': auraBusinessColors.rose,
            '--aura-business-green': auraBusinessColors.green,
            '--aura-business-orange': auraBusinessColors.orange,
            '--aura-business-blue': auraBusinessColors.blue,
            '--aura-on-strong': auraOnStrong,
            '--aura-radius-small': `${auraRadii.small}px`,
            '--aura-radius': `${auraRadii.default}px`,
            '--aura-radius-large': `${auraRadii.large}px`,
            '--aura-radius-pill': `${auraRadii.pill}px`,
            '--aura-shadow-small': 'var(--aura-palette-shadowSmall)',
            '--aura-shadow-medium': 'var(--aura-palette-shadowMedium)',
            '--aura-shadow-large': 'var(--aura-palette-shadowLarge)'
          },
          html: {
            minHeight: '100%',
            scrollBehavior: 'smooth'
          },
          body: {
            minHeight: '100%',
            margin: 0,
            backgroundColor: 'var(--aura-bg)',
            color: 'var(--aura-text)',
            WebkitFontSmoothing: 'antialiased'
          },
          '*': { boxSizing: 'border-box' },
          a: { color: 'inherit', textDecoration: 'none' },
          '::-webkit-scrollbar': { width: 10, height: 10 },
          '::-webkit-scrollbar-thumb': {
            background: 'var(--aura-border-strong)',
            border: '2px solid transparent',
            borderRadius: auraRadii.large,
            backgroundClip: 'padding-box'
          },
          ':focus-visible': {
            outline: '2px solid var(--aura-brand)',
            outlineOffset: 2
          },
          '@media (prefers-reduced-motion: reduce)': {
            html: { scrollBehavior: 'auto' },
            '*, *::before, *::after': {
              animationDuration: '0.01ms !important',
              animationIterationCount: '1 !important',
              scrollBehavior: 'auto !important',
              transitionDuration: '0.01ms !important'
            }
          }
        }
      },
      MuiPaper: {
        styleOverrides: {
          root: {
            backgroundImage: 'none',
            border: '1px solid var(--aura-border)',
            borderRadius: auraRadii.default,
            boxShadow: 'var(--aura-shadow-small)'
          }
        }
      },
      MuiCard: {
        styleOverrides: {
          root: {
            border: '1px solid var(--aura-border)',
            borderRadius: auraRadii.default,
            boxShadow: 'var(--aura-shadow-small)',
            transition: 'border-color 150ms, box-shadow 150ms, transform 150ms',
            '&:hover': {
              borderColor: 'var(--aura-border-strong)',
              boxShadow: 'var(--aura-shadow-medium)',
              transform: 'translateY(-2px)'
            },
            '@media (prefers-reduced-motion: reduce)': { '&:hover': { transform: 'none' } }
          }
        }
      },
      MuiButton: {
        defaultProps: { disableElevation: true },
        styleOverrides: {
          root: {
            minHeight: 44,
            borderRadius: auraRadii.small,
            fontWeight: 700,
            textTransform: 'none',
            transition: 'background-color 150ms, border-color 150ms, box-shadow 150ms, color 150ms, transform 150ms',
            '&:focus-visible': {
              outline: '2px solid var(--aura-brand)',
              outlineOffset: 2,
              boxShadow: '0 0 0 3px var(--aura-brand-tint)'
            },
            '&.Mui-disabled': { transform: 'none' }
          },
          containedPrimary: {
            backgroundColor: 'var(--aura-brand)',
            color: 'var(--aura-palette-primary-contrastText)',
            '&:hover': { backgroundColor: 'var(--aura-brand-600)', transform: 'translateY(-1px)' },
            '@media (prefers-reduced-motion: reduce)': { '&:hover': { transform: 'none' } }
          },
          outlined: {
            backgroundColor: 'var(--aura-surface)',
            borderColor: 'var(--aura-border)',
            color: 'var(--aura-text-2)',
            '&:hover': {
              backgroundColor: 'var(--aura-surface)',
              borderColor: 'var(--aura-border-strong)',
              color: 'var(--aura-text)'
            }
          },
          sizeLarge: { minHeight: 52, paddingInline: 22, fontSize: '15px' }
        }
      },
      MuiIconButton: {
        styleOverrides: {
          root: {
            width: 44,
            height: 44,
            border: '1px solid var(--aura-border)',
            borderRadius: 11,
            backgroundColor: 'var(--aura-surface)',
            color: 'var(--aura-text-2)',
            transition: 'border-color 150ms, box-shadow 150ms, color 150ms',
            '&:hover': { borderColor: 'var(--aura-border-strong)', color: 'var(--aura-text)' },
            '&:focus-visible': {
              outline: '2px solid var(--aura-brand)',
              outlineOffset: 2,
              boxShadow: '0 0 0 3px var(--aura-brand-tint)'
            }
          }
        }
      },
      MuiOutlinedInput: {
        styleOverrides: {
          root: {
            minHeight: 46,
            borderRadius: 11,
            backgroundColor: 'var(--aura-surface-2)',
            transition: 'background-color 150ms, box-shadow 150ms',
            '& .MuiOutlinedInput-notchedOutline': { borderColor: 'var(--aura-border)' },
            '&:hover .MuiOutlinedInput-notchedOutline': { borderColor: 'var(--aura-border-strong)' },
            '&.Mui-focused': {
              backgroundColor: 'var(--aura-surface)',
              boxShadow: '0 0 0 3px var(--aura-brand-tint)'
            },
            '&.Mui-focused .MuiOutlinedInput-notchedOutline': {
              borderColor: 'var(--aura-brand)',
              borderWidth: 1
            }
          }
        }
      },
      MuiInputBase: {
        styleOverrides: {
          input: { color: 'var(--aura-text)', '&::placeholder': { color: 'var(--aura-text-3)', opacity: 1 } }
        }
      },
      MuiInputLabel: {
        styleOverrides: { root: { color: 'var(--aura-text-2)', fontWeight: 650 } }
      },
      MuiFormHelperText: {
        styleOverrides: { root: { marginInline: 0, color: 'var(--aura-text-2)' } }
      },
      MuiAlert: {
        styleOverrides: {
          root: { border: '1px solid currentColor', borderRadius: auraRadii.small, alignItems: 'center' },
          standardSuccess: {
            backgroundColor: 'var(--aura-success-tint)',
            borderColor: 'var(--aura-success)',
            color: 'var(--aura-text)',
            '& .MuiAlert-icon': { color: 'var(--aura-success)' }
          },
          standardInfo: {
            backgroundColor: 'var(--aura-brand-tint)',
            borderColor: 'var(--aura-brand)',
            color: 'var(--aura-text)',
            '& .MuiAlert-icon': { color: 'var(--aura-brand)' }
          },
          standardWarning: {
            backgroundColor: 'color-mix(in srgb, var(--aura-warning) 12%, var(--aura-surface))',
            borderColor: 'var(--aura-warning)',
            color: 'var(--aura-text)',
            '& .MuiAlert-icon': { color: 'var(--aura-warning)' }
          },
          standardError: {
            backgroundColor: 'color-mix(in srgb, var(--aura-danger) 12%, var(--aura-surface))',
            borderColor: 'var(--aura-danger)',
            color: 'var(--aura-text)',
            '& .MuiAlert-icon': { color: 'var(--aura-danger)' }
          }
        }
      },
      MuiChip: {
        styleOverrides: {
          root: {
            border: '1px solid var(--aura-border)',
            borderRadius: auraRadii.small,
            backgroundColor: 'var(--aura-surface-2)',
            color: 'var(--aura-text-2)',
            fontWeight: 650
          },
          colorPrimary: {
            borderColor: 'var(--aura-brand)',
            backgroundColor: 'var(--aura-brand-tint)',
            color: 'var(--aura-brand)'
          },
          clickable: { '&:focus-visible': { outline: '2px solid var(--aura-brand)', outlineOffset: 2 } }
        }
      },
      MuiDialog: {
        styleOverrides: {
          paper: {
            border: '1px solid var(--aura-border)',
            borderRadius: auraRadii.large,
            backgroundColor: 'var(--aura-surface)',
            boxShadow: 'var(--aura-shadow-large)'
          }
        }
      }
    }
  });
}
