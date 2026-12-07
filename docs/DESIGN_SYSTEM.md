# Aura POS design system

Use the Aura theme, workspace shell and shared MUI controls. The owner's
`pos-prototype/modern-pos.html` sets the reference for the counter, and
`styleguide.html` describes its shared components. The template's Catalog
card layout, forms and modal order guide the manager experience.

## Run the catalogue

Use Node.js 22.

```sh
cd apps/web
npm ci --ignore-scripts --no-audit --no-fund
NEXT_PUBLIC_POSTHOG_PROJECT_TOKEN= npm run dev -- --hostname 127.0.0.1 --port 3004
```

Open [the component catalogue](http://127.0.0.1:3004/design-system). It
demonstrates the Catalog card and form states with fictional data. It uses no
merchant account or API. The route is available during local development.
[Catalogue source](../apps/web/app/design-system/page.tsx)

## Foundations

| Role | Source and use |
| --- | --- |
| Canvas and surface | Use `--aura-bg` for the workspace and `--aura-surface` for panels and dialogs. |
| Text and borders | Use the theme text, supporting text, and border roles. |
| Selection and action | Use brand for primary and focus states and brand tint for selected surfaces. |
| Feedback | Use the semantic success, warning and danger roles with readable state text. |
| Typography and spacing | Use the workspace type, weight, radius, elevation and spacing from the shared theme. |

[Theme source](../apps/web/theme.ts) · [Shared form and feedback controls](../apps/web/components/ui)

## Catalog management

The Catalog workspace uses a full-width header, category search, Products and
Services tabs, and a responsive grid. Keep the item heading, icon, subtype and
price aligned with the reference card. Make edit and archive visible on pointer,
touch and keyboard.

- Add item opens the form for the selected category. Place name and price
  first, then brand and stock for a product or duration for a service. Use
  the same Product form for gift merchandise.
- Display the location pricing mode by the price and use the Tax rate field
  for selection. The Tax rates dialog registers named rates. Present the
  server's final BRL price in Catalog and Sell.
- Keep Save and Cancel reachable when a compact dialog body scrolls. Label
  inputs and icon buttons, keep focus visible, give errors in text, and
  restore focus after closing. Use a confirmation when archiving.
- Sell keeps its catalog card and list modes. Include the authorized shop,
  location and register in the current sale context.

The reference shows US dollars, one fixed tax rate, editable contracts and
stored-value gift cards. The real shop uses BRL, product tax rates and a
location pricing mode. The pilot Catalog covers products and services.

Compare both themes and matching viewports, with the reference at 1440 × 900
and 390 × 844. Check a populated and empty category, add and edit, archive,
tax validation, keyboard focus, and the resulting item in Sell.
