# SaaS POS product requirements

## First counter-sale release

The first release serves one São Paulo shop in BRL. A cashier can make a
walk-in sale or attach a customer. The shop sells priced products, including
gift merchandise, and one-off catalog services such as gift wrapping.
The shop handles fiscal documents through its existing process.

| Person | Outcome |
| --- | --- |
| Shop owner or manager | Prepare the register, catalog and item taxes. Give employees access through tenant membership. |
| Cashier | Build a sale, collect the amount due, and retrieve its numbered receipt. |
| Customer | Pay as a walk-in or have the sale associated with their profile. |

## Shop and catalog setup

- **AC-01.** Provision one merchant, location, register and first owner.
  The owner signs in and sees that register in Sell. A manager can register,
  search, edit and archive products, gift sets and one-off services. Sell
  shows committed changes when the cashier returns.
- **AC-08.** The server checks active tenant membership and role. An Owner or
  Admin can manage the catalog. A Member can browse Sell. Another tenant
  cannot access the shop's settings, managed products or tax rates.
- **AC-10.** The manager registers a tax rate and assigns it to the item.
  The form shows the location's pricing mode. At a 10% rate, a product
  entered at R$100 appears in Sell at R$100 when tax is included and
  R$110 when tax is added. An invalid price has a field error.
- **AC-14.** The public landing starts the hosted account flow. A signed-out
  visit to `/sell` returns to the landing page. Both Sign in links on
  Sign up open the login form. With demo autofill on, picking a seeded
  profile fills its email and password on any host.

Follow [shop setup](LOCAL-DEVELOPMENT.md#provision-the-first-pos-shop) and
the [catalog design reference](DESIGN_SYSTEM.md#catalog-management).

## Clients and staff

- Active shop members can search Clients by name, email or phone. They can
  register a client with a full name, add optional contact details, and set
  a tag and avatar. New is the default tag. Keep clients with the same name
  as separate records. An Owner or Admin can archive clients.
- In Sell, search active customers by name, email or tag. Cashiers can
  create a client in Clients and return to the current ticket, then choose the
  client explicitly. They can change or remove the customer and leave the
  sale as a walk-in. The register keeps the customer with the saved ticket.
- An Owner or Admin can register, search, edit and archive staff profiles.
  Active staff appear as provider choices for a selected service. Staff
  titles and client tags are labels. Use tenant membership to grant login
  access. Staff contact details are visible in the manager directory.

Follow the [directory and picker design](DESIGN_SYSTEM.md#clients-and-staff).

## Current Sale and parked tickets

- Repeat products and gift merchandise increment the same line. Each
  service selection adds its own line with an assignable provider.
  Quantity changes and removals update the total. Clear all removes the
  active ticket, including the customer and tip.
- The register keeps one active sale. Park a nonempty ticket and resume or
  discard it from Parked sales. Resuming a parked ticket parks any nonempty
  active ticket in the same operation. Reload restores the active sale
  and parked tickets for that register.
- Orders calculates subtotal, tax, tip and total in BRL. A percentage tip
  uses the service subtotal before tax when it is positive, or the full
  item subtotal otherwise. Choose No tip, 15%, 18%, 20%, 25%, or a custom
  amount. The tip recipient is separate from each service provider.
- Charge checks the current prices and taxes. Review changed amounts
  before proceeding. Remove any unavailable item to get a usable quote.

Follow the [ticket design](DESIGN_SYSTEM.md#current-sale-and-parked-tickets).

## Product decisions

- The landing page describes the product's full goal, including features
  outside the first release. Keep its claims.
- The interface stays in English for now. A Brazilian Portuguese translation
  is planned.
- Unreleased workspace features stay visible and are marked as coming soon.
- The demo keeps its business names and the catalog items' default icons.

## Remaining counter-sale work

1. Complete the sale once and issue an itemized, numbered receipt. Cash
   validates the amount and shows change. Cashiers record Pix and card
   approved in the shop's existing payment tools. Card reader is available
   for any sale. A keyed or saved card requires an attached customer and the
   payment provider handles the card details.
2. Reopen the receipt by number and check daily cash received less change.
   Preserve the sale amounts and payment method after catalog edits.

Measure the first release by completing a walk-in and an identified sale,
retrieving both receipts, recovering a checkout retry without a duplicate,
and reconciling cash against completed sales.

Booking, refunds, counted drawers, recurring contracts, stored-value gift
cards and inventory movements are separate work.
