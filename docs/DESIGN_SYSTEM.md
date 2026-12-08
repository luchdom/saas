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
demonstrates Catalog, Clients, Staff and Current Sale components with
fictional data. It uses no merchant account or API. The route is available
during local development.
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

## Clients and staff

Use the template's compact search, shared person cards and responsive grid.
Each card shows the person’s avatar, full name and contact details, followed
by the appropriate actions. Show the client tag or the staff job title
alongside the name. Keep edit and archive actions visible on touch and
keyboard. Ask for confirmation before archiving.

Use a compact form in the template’s field order. The name is required.
Staff have an optional job title. Email and phone are optional in both
forms. The client form shows the four tag choices. Both forms share the
eight labeled avatar colors. Focus Full name on opening and return focus
to the triggering action on close. If archive removes that action, focus
the directory search.

In Sell, the customer row starts with Add customer and Walk-in sale. The
picker shows names, emails and tags. The service provider picker uses the
same avatar and row components with name and job title. Both dialogs focus
search on opening and keep rows reachable on mobile. Verify light and dark
theme at the same widths as Catalog.

## Current Sale and parked tickets

Use the shared ticket rows, quantity stepper, provider chips and tip
selector. Product rows show quantity controls. Service rows show
their own provider control. Both show a labeled remove action.

Keep the ticket beside the catalog on desktop. On compact screens,
open Current Sale as a drawer with a reachable close action. Keep the total,
Park and Charge at the bottom while items and tip controls scroll.
Show tax as **Tax included** or **Tax** according to the location setting.
Use the amount returned by the server for the total and Charge label.

Show the parked count on its trigger. Each card shows a customer or
Walk-in, ticket number, time, item count, preview, amount, Resume and
Discard. Explain when resuming also parks the active ticket. Review
changed totals and unavailable lines in the shared Review sale dialog.
Keep pending feedback and keyboard focus local to the affected control
or dialog. Close an open assignment or tip editor if another cashier
changes the saved sale. The cashier can reopen it on the latest ticket.

Inspect a populated, empty or unavailable ticket, the tip dialog, parked
cards and quote review in the catalogue. Compare desktop and compact views
in both themes against the counter reference.
[Current Sale examples](../apps/web/app/design-system/sale-examples.tsx)
