import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';
import {
  auraColorSchemes, auraRadii, auraShadows, createAppTheme
// @ts-ignore Node's type-stripping runtime requires the explicit TypeScript extension.
} from '../theme.ts';

const themes = { light: createAppTheme('light'), dark: createAppTheme('dark') };
type TestTheme = { defaultColorScheme: string; colorSchemes: Record<string, { palette: Record<string, unknown> }> };
const generated = themes.light as unknown as TestTheme;

function relativeLuminance(hex: string) {
  const channels = hex.match(/[a-f\d]{2}/gi)?.map(value => Number.parseInt(value, 16) / 255) ?? [];
  assert.equal(channels.length, 3, `Expected a six-digit color, received ${hex}`);
  const [red, green, blue] = channels.map(value => value <= 0.04045 ? value / 12.92 : ((value + 0.055) / 1.055) ** 2.4);
  return 0.2126 * red + 0.7152 * green + 0.0722 * blue;
}

function contrastRatio(foreground: string, background: string) {
  const values = [relativeLuminance(foreground), relativeLuminance(background)].sort((a, b) => b - a);
  return (values[0] + 0.05) / (values[1] + 0.05);
}

assert.equal(generated.defaultColorScheme, 'light');
assert.equal((themes.dark as unknown as TestTheme).defaultColorScheme, 'dark');
assert.deepEqual(Object.keys(generated.colorSchemes).sort(), ['dark', 'light']);

for (const mode of ['light', 'dark'] as const) {
  const palette = generated.colorSchemes[mode].palette as Record<string, any>;
  const expected = auraColorSchemes[mode];
  assert.deepEqual({
    background: palette.background.default, surface: palette.background.paper,
    surface2: palette.background.surface2, surface3: palette.background.surface3,
    border: palette.divider, borderStrong: palette.borderStrong,
    text: palette.text.primary, text2: palette.text.secondary, text3: palette.text.tertiary,
    brand: palette.primary.main, brand600: palette.primary.dark, brandTint: palette.brandTint,
    success: palette.success.main, successTint: palette.successTint,
    danger: palette.error.main, warning: palette.warning.main
  }, expected);
  assert.deepEqual(themes[mode].aura.radii, auraRadii);
  assert.deepEqual(themes[mode].aura.shadows, auraShadows[mode]);
  assert.deepEqual(themes[mode].shadows.slice(1, 4), Object.values(auraShadows[mode]));
  assert.deepEqual([palette.shadowSmall, palette.shadowMedium, palette.shadowLarge], Object.values(auraShadows[mode]));
  const primaryForeground = palette.primary.contrastText as string;
  assert.ok(
    contrastRatio(primaryForeground, palette.primary.main) >= 4.5,
    `${mode} primary action foreground must meet WCAG AA contrast`
  );
  assert.ok(
    contrastRatio(primaryForeground, palette.primary.dark) >= 4.5,
    `${mode} primary action hover foreground must meet WCAG AA contrast`
  );
}

assert.equal(themes.light.shape.borderRadius, 14);
assert.equal(themes.light.typography.h1.fontSize, '30px');
assert.equal(themes.light.typography.h2.fontSize, '21px');
assert.match(String(themes.light.typography.fontFamily), /Inter/);
for (const name of ['MuiCssBaseline', 'MuiPaper', 'MuiCard', 'MuiButton', 'MuiIconButton',
  'MuiOutlinedInput', 'MuiInputBase', 'MuiAlert', 'MuiChip', 'MuiDialog']) {
  assert.ok(themes.light.components?.[name as keyof typeof themes.light.components], `${name} override is required`);
}

const source = readFileSync(fileURLToPath(new URL('../theme.ts', import.meta.url)), 'utf8');
for (const forbidden of ['Space Grotesk', '#14532d', '#f4efe4']) assert.equal(source.includes(forbidden), false);
const provider = readFileSync(fileURLToPath(new URL('../components/theme-mode-provider.tsx', import.meta.url)), 'utf8');
for (const required of ['useColorScheme', 'modeStorageKey={storageKey}', 'defaultMode={initialMode}']) assert.ok(provider.includes(required));
// Hosted sign-in changes only the shared cookie, so the app must adopt it over its own stored mode
// before writing the cookie again.
assert.match(provider, /if \(savedMode && savedMode !== mode\) setMode\(savedMode\);/, 'adopt the theme saved by hosted sign-in');
assert.match(provider, /if \(!reconciled\) return;\s*document\.cookie = `saas-color-mode=/, 'do not overwrite the shared cookie before reconciling');
const rootLayout = readFileSync(fileURLToPath(new URL('../app/layout.tsx', import.meta.url)), 'utf8');
assert.ok(rootLayout.includes('savedMode={savedMode}'), 'pass the saved cookie mode to the theme provider');
