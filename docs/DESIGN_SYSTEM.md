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
demonstrates the page loader, account menu, preferences, business selector,
and Catalog, Clients, Staff and Current Sale components with fictional data.
It uses no merchant account or API. The route is available during local
development.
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

For a new or changed control, compare the matching template state at desktop
and mobile widths. Reuse the shared component and demonstrate the state in
the catalogue. Use neutral styling when changing a selection. Reserve danger
styling for destructive actions such as archiving a record.

Use the shared search field in Sell, the directory headers and the person
pickers. Use the shared dialog frame for editor and confirmation dialogs.
Place the title and optional subtitle above the divider, labels above
inputs, and the outlined Cancel action beside the primary action in the
footer. Show the same form and selection states in the catalogue.

## Public landing

Use the composition in the owner's `pos-prototype/landing.html` for `/`.
Label the product tour's mockups, pricing and customer stories as examples.
The Sign in and Sign up actions open hosted Identity. Show expired-session
and sign-in errors above the hero when the visitor returns to the landing.
Hosted Identity opens in the theme saved in the web app's `saas-color-mode`
cookie, and its theme toggle writes the same cookie. The web app adopts that
cookie over its own stored mode on the next load. Cookies are shared by host,
so this works while the web app and Identity share a host name.

[Landing source](../apps/web/app/page.tsx)

## Signed-in layout

Use the shared workspace layout for the sidebar, top bar, and account controls.
Compose each page in its main content area with the shared page headings and
content styles. Keep navigation and account controls in place and interactive
while the page changes. Highlight the active destination in the sidebar.

Use the POS route loader when the next page is pending. It shows a barcode
scan followed by a printed receipt. The loader fits the main area and uses
the Aura theme in light and dark mode. Reduced-motion settings show a still
illustration with the same status text. Use the shared content area for
empty and error states as well.

[Workspace shell](../apps/web/components/workspace-shell.tsx) ·
[POS route loader](../apps/web/components/ui/pos-route-loader.tsx)

Keep the signed-in screens clear of sample-data banners. Put demo-account
selection on sign-in. Use in-workspace feedback for actual errors, pending
operations, access changes, and confirmations.

### Toasts and inline status

Show confirmations and short-lived outcomes in the shared floating toast,
such as a saved record, a changed business or a failed one-off action. The
toast sits at the bottom center above dialogs and never moves page
content. It uses the inverse Aura surface with a severity icon, matching the
counter reference. Success and info hide after five seconds, and pointer or
keyboard focus pauses the timer. Warnings and errors stay until the person
dismisses them.

Keep a message inline when it describes the current page or form rather than
an event. Examples are a load error with Retry, lost access, form validation,
changed prices on the ticket and a missing shop setup.

[Toast](../apps/web/components/ui/toast.tsx)

## Profile and account menu

Use the shared account menu with a full-width divider before Sign out. The
Businesses card shows each authorized business, the membership role and
the active business. Switch from the card or top bar using the same
workspace action.

Use the shared segmented control for Theme and Default catalog view.
Card and List map to the same browser preference as the view controls in
Sell. Show account details and controls supported by the workspace.

[Account examples](../apps/web/app/design-system/account-examples.tsx)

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
picker shows names, emails and tags. When a customer is attached, show a
neutral Walk-in sale choice below search using the same picker row layout.
Choosing it clears the customer from the ticket, keeps the items and prices,
and returns focus to the customer control. Select a client in the catalogue's
Sale pickers example to exercise this state.

The service provider picker uses the same avatar and row components with
name and job title. Both dialogs focus search on opening and keep rows
reachable on mobile. Verify light and dark theme at the same widths as
Catalog.

## Current Sale and parked tickets

Use the shared ticket rows, quantity stepper, provider chips and tip
selector. Product rows show quantity controls. Service rows show
their own provider control. Both show a labeled remove action.

Show the catalog's **Low stock** text in the warning role on available
catalog cards and ticket rows. Mix the warning with the text
color so the 12 px label keeps at least 4.5:1 contrast in both themes. Let the
category tabs scroll without a visible scrollbar, and fade the clipped edge so
a partly hidden category reads as more to scroll.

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
