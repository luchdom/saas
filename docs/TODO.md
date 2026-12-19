# Open follow-ups

Work left from the December 2026 UI review of the Sell workspace. Remove an
item when it ships or when the owner drops it. Record agreed product decisions
in the [PRD](PRD.md#product-decisions), not here.

## Planned

- [ ] **Brazilian Portuguese interface.** Translate the workspace, sign-in and
  landing page into pt-BR. The interface is in English today while the demo
  data and currency are Brazilian.

## Security

- [ ] **Update the ASP.NET Core Identity packages.** The build reports known
  vulnerabilities in `Microsoft.Extensions.Identity.Core` 10.0.5 (high,
  GHSA-fq9x-gv3c-8fxr) and `Microsoft.AspNetCore.Identity.EntityFrameworkCore`
  10.0.5 (moderate, GHSA-47j5-f64q-w7xc). Move both to a patched release and
  rerun the test suites.

## Done in the review

- Current Sale keeps several lines and survives tab changes and searches
  (PR #13).
- Low-stock labels use the warning color.
- Category tabs hide the scrollbar and fade the cut-off edge.
- The browser title and sign-in page say Aura POS.
- Confirmations show as floating toasts instead of pushing the page down.
- The sign-in page lists the seeded demo users and fills in their credentials
  when `SAAS_DEMO_AUTOFILL=true`.
- The sign-in page opens in the theme last chosen in the web app.
