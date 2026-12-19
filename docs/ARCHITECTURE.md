# SaaS Backend Baseline Structure

This project follows the modular monolith architecture documented in:

- `docs/SaaS-Backend-Architecture-Spec.md`
- `AGENTS.md`

## Baseline folders scaffolded

- `Modules/` with baseline modules: `Auth`, `Memberships`, `Billing`, `Catalog`, `Orders`
- `Modules/Tasks` as the reference implemented vertical-slice module
- `Modules/Tenants` as the tenant lifecycle and lookup module
- `Modules/Memberships` as the tenant-membership lifecycle and administration module
- Per-module baseline subfolders:
  - `Data/Entities`
  - `Data/Configurations`
  - `Data/Repositories`
  - `Data/Mappers`
  - `Services/`
- `Infrastructure/` with cross-module concerns:
  - `Authentication`, `Email`, `Storage`, `Payments`, `Messaging`, `Caching`, `Time`
- `Shared/` with app-wide reusable components:
  - `Configuration`
  - `Results`, `Behaviors`, `Exceptions`, `Constants`, `Extensions`

Use-case implementations should be added as vertical-slice folders under each module (for example `CreateMembership/`, `GetMembership/`, etc.).

## Frontend baseline

The repo now includes a standalone web app under `apps/web`:

- Next.js App Router
- MUI theme and shell
- public, server-rendered and session-agnostic landing at `/` with hosted
  sign-in and a protected POS entry at `/sell`
- shared workspace shell with server-authorized merchant context and
  responsive navigation for Sell, Clients, Staff, Catalog, Members and Profile
- local development `/design-system` catalogue for shared UI and sample states
- server-side backend adapter in `apps/web/lib/backend.ts`
- server-owned PKCE and encrypted cookie session boundary in `apps/web/lib/session.ts`

The web app is isolated from the backend authentication transport. Normal sessions send an OpenIddict bearer access token plus the selected `X-Tenant-Id` context header. The temporary Development Session Adapter is isolated at `/development/session` and has no customer-route entry point. Its page and mutation API require both `NODE_ENV=development` and the exact `SAAS_ENABLE_DEVELOPMENT_SESSION_ADAPTER=true` opt-in, and remain `404` in production, published demo mode, or malformed demo configuration. While enabled, its cookie temporarily takes precedence over a preserved OIDC session; reset clears only that Development cookie so the OIDC session is restored. The adapter emits `X-Debug-User-Id` and `X-Debug-Platform-Role` only through the backend's existing Development safeguards.

Frontend PostHog access is isolated behind `apps/web/lib/analytics.ts` and one root client boundary. It is build-time opt-in and otherwise a no-op. The boundary uses memory-only SDK state, attaches only bounded environment/release and opaque authenticated user/current-tenant identifiers, resets context across public routes and identity changes, and replaces client errors with a generic captured error. Locally enforced hard-offs prevent automatic events, surveys, experiments, feature flags, performance/network/log capture, and provider settings from expanding collection. Session replay is the only automatic surface retained; all input/text and URL-like data is masked or redacted. Browser JavaScript still never receives the server-owned access or ID tokens.

## Authentication boundary

The intended browser flow is Authorization Code + PKCE with account UI hosted by the authorization server:

1. The public `/` landing starts hosted **Sign in** and **Create an account**
   without loading protected data. Direct `/sell` access resumes a
   valid session or sends the visitor to the public landing. A server route
   clears malformed, partial or expired sessions before landing shows the
   recovery message.
2. Sign in or Create account starts a server-owned Next.js transaction with a validated local return location. Next.js redirects the browser to `/connect/authorize` with PKCE, state, and nonce; Create account hands that authorization request to the server-hosted `/Account/Register` route.
3. The authorization server challenges unauthenticated users to its server-rendered `/Account/Login` Razor Page.
4. Credentials are posted only to the authorization server, which creates its ASP.NET Core Identity cookie and resumes authorization.
5. OpenIddict returns an authorization code to the Next.js callback.
6. The Next.js server validates one-time state, exchanges the code and PKCE verifier at `/connect/token`, and verifies the ID-token signature, issuer, audience, expiry, and nonce.
7. Access and ID tokens are kept in separate bounded AES-GCM-encrypted, HTTP-only cookies with a shared binding and expiry. Browser JavaScript, URLs, analytics, and application logs never receive them.
8. Protected dashboard requests use the access token from the server session. Merchant navigation is shown only for an authorized membership; platform roles alone do not grant a customer workspace. Logout clears the paired local cookies and redirects through OpenIddict end-session so the authorization-server Identity cookie and protocol state are cleared too.

OpenIddict uses repository-safe development certificates only in Development. Every other environment fails startup unless separate currently valid signing and encryption PFX certificates with private keys are supplied through typed external configuration. Relative paths resolve from the API content root and keys are loaded with ephemeral process storage; sanitized failures never disclose paths, passwords, or certificate identity. Unchanged files preserve credentials across ordinary restarts. This singular-certificate foundation intentionally makes manual replacement disruptive and requires a drain/reauthentication procedure; multiple simultaneously active credentials and seamless rotation remain a separate design.

Registration, verification, and password-recovery pages are also hosted by the authorization server. The Next.js app initiates login/logout and handles the callback; it must not implement credential forms that call a JSON password-login API. Resource APIs receive bearer tokens, never passwords.

The registration confirmation URL `/Account/Verify` is an inbound Razor
route. Sign-in links generate the canonical `/Account/Login` route and
preserve the request to continue authorization.

The arbitrary user/tenant/role picker remains only as visibly labeled local scaffolding under `next dev`. It is not a fallback for a missing, expired, partial, or invalid PKCE session, and it is unavailable from a production build.

### Published demo mode

By default, the demo selector fills the profile email and the operator
supplies the password. A public sample-data demo can set
`SAAS_DEMO_AUTOFILL=true` so that picking a profile also fills the demo
password, on any host. Every visitor to the sign-in page then receives the
demo password, so use it only with a disposable password and fictional data.
Those login responses use `Cache-Control: no-store`, and the password never
appears in logs. Use a dedicated database for sample data.
[Local environment settings](LOCAL-DEVELOPMENT.md#use-fictional-demo-data)

The application permits deterministic sample data in a published boilerplate demonstration only when `SAAS_DEMO_MODE` is explicitly enabled. Demo tenants, memberships, Identity accounts, roles, subscriptions, and feature records are isolated from real environments and contain no sensitive data. Seeded demo accounts authenticate through the same server-hosted Identity + PKCE flow described above.

Published demo mode is not permission to expose the Development header/session bypass. A browser cannot manufacture a user ID, membership, tenant, or platform role; the fixed server-owned profiles and sample subscription are visibly identified as demo behavior.

## Implemented backend baseline

The repo now includes:

- module-owned `AuditDbContext` under `Modules/Audit/Data`
- module-owned `AuthDbContext` under `Modules/Auth/Data`
- module-owned `BillingDbContext` under `Modules/Billing/Data`
- module-owned `CatalogDbContext` under `Modules/Catalog/Data`
- module-owned `OrdersDbContext` under `Modules/Orders/Data`
- module-owned `CustomersDbContext` under `Modules/Customers/Data`
- module-owned `StaffDbContext` under `Modules/Staff/Data`
- module-owned `TasksDbContext` under `Modules/Tasks/Data`
- module-owned `TenantsDbContext` under `Modules/Tenants/Data`
- module-owned `MembershipsDbContext` under `Modules/Memberships/Data`
- reference FastEndpoints + MediatR slices under:
  - `Modules/Auth/GetMe`
  - `Modules/Tasks/GetTasks`
  - `Modules/Tasks/GetTask`
  - `Modules/Tasks/CreateTask`
  - `Modules/Tasks/UpdateTask`
  - `Modules/Tasks/CompleteTask`
  - `Modules/Tasks/DeleteTask`
- tenant-scoped reference slices under:
  - `Modules/Tenants/GetCurrentTenant`
  - `Modules/Tenants/GetTenant`
  - `Modules/Tenants/GetMyTenants`
  - `Modules/Tenants/GetAdminTenants`
  - `Modules/Memberships/ListMemberships`
  - `Modules/Memberships/AddMembership`
  - `Modules/Memberships/ChangeMembershipRole`
  - `Modules/Memberships/DeactivateMembership`
  - `Modules/Catalog/ListCatalog`
- shared typed configuration under `Shared/Configuration`
- health endpoints at `/health/live`, `/health`, and `/health/ready`
- maintenance commands via `dotnet run --project src/SaaS/SaaS.csproj -- --migrate [--seed]`

## Development headers

The backend currently uses lightweight development headers to exercise multi-tenant and current-user flows locally:

- tenant-scoped task and tenant-resolution flows expect `X-Tenant-Id`; the header selects context but grants no authority
- current-user membership flows accept `X-Debug-User-Id` in Development
- task access and `GET /api/me/current-tenant` now validate tenant membership, not just header shape
- platform-role behavior accepts `X-Debug-Platform-Role` in Development

Task and Catalog handlers derive the active tenant from `ITenantAccessService` after user, tenant, membership, and platform-role validation. Commands and Catalog query DTOs do not accept a caller-supplied tenant ID. Task repositories then apply explicit `TenantId` predicates to list, read, update, and delete operations; this module intentionally does not rely on global EF query filters. Cross-tenant item lookups and mutations remain non-disclosing `404` responses.

### Tenant-scoped Sell catalog

`Modules/Catalog` owns catalog app models, persistence entities, mapping, the `CatalogDbContext`, published-demo-only reconciliation, and the `ListCatalog` vertical slice. `GET /api/catalog` accepts only item type, bounded search, and pagination input; the authenticated current-user boundary derives and authorizes the selected tenant. Empty search lists active items for Products, Services, Contracts, or Gift Cards. Non-empty search crosses types using PostgreSQL full-text ranking plus `pg_trgm` similarity, with tenant and active predicates inside the SQL and deterministic tie-breaking/pagination.

The response exposes display fields and the server default `grid` view.
The server returns the payable item amount using the tenant's POS pricing
settings. The browser may retain a validated device-local grid or list
preference. Selection of merchandise or a one-off service sends a
command to Orders, which owns the saved Current Sale and quote.

### POS shop provisioning

Tenants owns the `pos_shops` record with stable location and register IDs,
display names and the pricing mode. The pilot has one configured shop per
tenant. `GET /api/pos/shop` reads the selected shop for an active tenant
member. A tenant without POS settings can still use the existing Sell
catalog.

The operator's `--provision-pos-shop` command creates a tenant, settings and
initial Owner membership in one PostgreSQL transaction. It reads the
verified ordinary account from Auth and uses Memberships to create the role.
The command serializes requests on the tenant slug, records one audit event
on creation and returns the same IDs on an exact retry. It returns an
explicit conflict if the existing shop or owner differs.
[Operator instructions](LOCAL-DEVELOPMENT.md#provision-the-first-pos-shop)

### Catalog management and taxes

Catalog owns managed products, one-off services and tax rates. An ordinary
account with an active Owner or Admin tenant membership can manage the
catalog. Platform operator roles and assisted access cannot manage it. The
server verifies membership, tenant and item scope, and uses the version
supplied from the editor for an edit or archive. One create request ID
identifies an open item form so a retry can return its saved result. Writes
and audit events share a transaction. The same PostgreSQL data and search
indexes feed Sell. The web actions check that the page's shop still matches
the server-authorized session before loading results or making changes.

A managed item takes a tenant-owned tax rate, including a rate of zero. The
item stores the entered BRL price. For an inclusive location the payable
price is the entered price. For an exclusive location multiply the entered
price by one plus the percentage divided by 100, rounded to two decimal
places with midpoint rounding away from zero. Validate the payable maximum
alongside the entered price so Sell can render every managed item. Rows with
historical missing tax settings keep their earlier display amount. Catalog
withdrawal archives an item, removing it from Sell while leaving its record.

Use request completion logs and the returned correlation ID to diagnose
validations or permission failures. Catalog audit records capture operation,
actor and merchant, with no form values. Use the existing scoped
[observability tools](OBSERVABILITY.md#verification).

### Shared signed-in layout

The workspace pages use `/sell`, `/clients`, `/staff`, `/catalog`,
`/members`, and `/profile`. The former dashboard URLs redirect to these
paths. The signed-in layout renders the sidebar, top bar and main content
outlet once. Each page supplies its content and verified workspace
presentation. The route loading and error boundaries replace only the main
content. Use shared layout and page components for new workspace pages.

The layout and pages can share the workspace lookup within one server render.
Protected pages and actions continue to authorize data access on the server.
When a page arrives for a different session or business scope, the main
content waits for a refreshed layout. The in-memory Sell draft lives above
the outlet, so the selected item survives a visit to Clients and back.
Changing the authorized scope resets that draft.

The Profile Businesses card submits through the same server-authorized
switch form as the top bar. Sell and Profile read and write the same
browser preference for Card or List view. The preference controls the
display on that device.

### Client and staff profiles

`Modules/Customers` and `Modules/Staff` own their profile tables and
migration histories. All profile and picker routes under `/api/clients`
and `/api/staff` require an OpenIddict bearer token, a persisted ordinary
account and active tenant membership. Any member can search, register and
edit clients. Only Owners and Admins can archive clients and view or
manage the full Staff directory. Cashiers receive active staff IDs, names,
job titles and avatar colors from the picker. Platform operators and
assisted sessions have no People access.

Reads and writes use the authorized tenant and a tenant-scoped profile ID.
Writes recheck account and membership authority inside the transaction,
including locks on tenant, account and membership state. A create request
can be retried without writing another row. Edits and archives check the
version. Archive keeps the profile ID and hides the record from both
directories and pickers. Future completed sales retain their own receipt
data. Successful changes and their fixed audit actions commit together.
Search terms, names and contact details stay out of audit and request logs.

Sell actions compare the authorized workspace and a server-derived
session scope before reading a directory. Orders reads customer and staff
choices through tenant-scoped picker contracts. It stores picker IDs and
display snapshots, and checks profiles when showing a ticket. A missing or
archived profile is cleared from the selection. Item lines and amounts
stay available. Published demo mode uses embedded, module-owned
manifests validated against the core fictional tenant keys.

### Current Sale and parked tickets

Orders owns the saved active sale, parked sales and draft quote. The
web actions use the current server-authorized workspace and register.
`GET /api/pos/sale-drafts` reads the register state.
`POST /api/pos/sale-drafts/commands` updates it using a command ID and
expected version. Both require an ordinary bearer-authenticated
account with active membership in the configured shop.

`OrdersDbContext` stores the tenant-and-register snapshot and command
journal. A write rechecks active account and membership under lock and
serializes edits with a transaction-scoped PostgreSQL advisory lock.
The new register state, command receipt, and audit event commit together.
An identical retry by the same actor returns the latest register and the
original applied version. A stale version or a changed payload for a
known command ID returns a conflict. Resuming a ticket parks any
nonempty active ticket in the same transaction.

Orders reads active items and tax rates from Catalog and the pricing mode
from Tenants. It uses decimal BRL amounts and rounds halfway values away
from zero. Resume and `ReviewTotals` recheck the quote. Saved lines that can
no longer be sold remain available for correction. Review returns the
register version and the checked quote for later checkout work.

Use the active register read to inspect the saved state. Use Parked sales
to resume or discard a ticket with the current register version. Match a
failed request to its correlation ID. Audit records keep the actor,
workspace and action. Customer and staff contact details stay out of the
draft snapshot and audit event. [Observability guide](OBSERVABILITY.md#verification)

## Platform Roles

The backend now models a small platform role layer above tenant membership:

- `User`: normal tenant member behavior
- `Support`: cross-tenant read access for diagnostics/support workflows plus bounded assisted access
- `Admin`: cross-tenant read/write access, user and role management, plus bounded assisted access

Role-aware tenant access is enforced through reusable auth/tenancy services, while tenant membership remains the normal source of tenant-scoped permissions. Platform access never invents a tenant membership role: a cross-tenant Support or Admin context has a null `tenantRole` unless that actor is also an actual tenant member.

`PlatformAuthorizationService` is the single mapping from `PlatformRole` to the descriptive permission snapshot returned by `GET /api/me`. That response also carries the authenticated account's server-derived `accountDisplayName` from the standard name claim; it is presentation data and grants no authority. Authorization decisions must call `IPlatformAuthorizationService.HasAccess` with a `PlatformAccessRequirement`; handlers must not authorize from response booleans or scattered role-name checks. To add a platform permission, declare the requirement in `PlatformAccessRequirement`, add its role mapping in `PlatformAuthorizationService`, expose a matching API/web snapshot field when clients need it, and extend the role-matrix tests. `ManageUsers` covers user mutations, while `ManageRoles` covers role assignment and mutation; tenant roster reads continue to use read access plus tenant membership rules.

### Tenant membership administration

`Modules/Memberships` solely owns the current `tenant_memberships` mapping, lifecycle model, demo reconciliation, repository, and administration slices. `GET /api/admin/tenants/{tenantId}/members` returns a bounded Active/Inactive page and optionally searches only the accounts already present in that tenant. POST adds or reactivates an existing active ordinary User by email, PUT changes role using a required numeric `expectedVersion`, and DELETE deactivates using the same concurrency contract. Missing, inactive, locked, privileged, and unrelated add targets share a non-disclosing response; membership IDs are always tenant-scoped.

Every administration route requires the route tenant to equal `X-Tenant-Id`. Tenant Owners may manage all roles except the final active Owner; tenant Admins may add/reactivate or deactivate Members only. Platform Admin uses explicit `ManageUsers`/`ManageRoles` permissions. Support, Members, and assisted sessions cannot mutate. The repository revalidates the real actor, tenant, target, persisted platform and membership roles, and final-owner state inside one serializable PostgreSQL transaction with a tenant advisory lock. Before the transaction's first snapshot-producing query, the Auth-owned authority initializer holds `AspNetUserRoles` in PostgreSQL `SHARE` mode; account and tenant rows then use share locks. This ordering ensures both in-flight and later inserts for previously absent actor/target assignments cannot cross the authorization decision and commit boundary.

Membership state and its immutable audit event share the exact connection and transaction across the Memberships, Auth, Tenants, and Audit DbContexts. Successful mutations therefore commit together with actor, tenant, target, old/new role, outcome, correlation, and time. Denied decisions are also audited; serialization failures use a separate denial append before returning a stable conflict, and audit failure fails closed.

### Support/Admin assisted access

`IAssistedAccessService` is the application boundary for starting, resolving, checking, and ending assisted access. It accepts only an ordinary authenticated, active `Support` or `Admin` actor whose persisted platform role still matches the bearer context, and an active ordinary `User` who belongs to the selected active tenant. The actor's actual platform role is retained; Admin is never relabeled as Support. The default duration is 10 minutes, the configured maximum defaults to 15 minutes, and startup rejects any configured maximum above the hard 30-minute ceiling. A requested duration outside the configured range is rejected rather than clamped.

The service preserves `ActorUserId`/`ActorRole` separately from `EffectiveUserId`/`EffectiveRole`, plus the assisted-session and tenant IDs. Resolution verifies that the currently authenticated actor owns the stored session, revalidates both accounts and the target membership, and only then activates the effective context for the remainder of the request. Existing `UserId` and `Role` context aliases deliberately mean the effective identity; the immutable actor fields remain available to authorization, current-user responses, audit, and banner transport. Assisted contexts require the effective user's membership, cannot change tenant, never inherit the actor's cross-tenant bypass, and are denied platform user, role, billing, or assisted-access administration.

Lifecycle events are the durable session record. PostgreSQL serializes starts per actor and resolve/end transitions per session; partial unique indexes enforce one copy of each lifecycle action and one denied/expired/ended terminal event under races. Expired or ended sessions fail closed immediately. Reasons are trimmed, single-line, 10–500 characters, and reject common credential-assignment or bearer-token patterns. They are immutable audit data: callers and future UI must warn operators never to enter credentials, tokens, customer payloads, or other secrets.

The bounded HTTP transport exposes tenant and eligible-target discovery, session start, status, and exit under `/api/assisted-access`. Every endpoint requires the OpenIddict validation bearer scheme. Assisted requests retain that original actor bearer and add exactly one canonical opaque session reference in `X-Assisted-Access-Session`; middleware resolves it before endpoint authorization. Missing, malformed, expired, ended, wrong-actor, or otherwise unauthorized references fail closed, and cookie/debug-header identity cannot activate the transport. Status and `GET /api/me` expose separate safe actor/effective/session/tenant state for a persistent visible banner and explicit exit, while reason, tokens, and raw session contents stay out of responses, URLs, claims, logs, and analytics. The owner/support audit UI remains a separate product slice.

The Next.js BFF keeps that opaque reference in a separate versioned AES-GCM HTTP-only assisted cookie, bound to the verified OIDC actor ID, role, binding, locked tenant, and the shorter of backend/OIDC expiry. It never replaces the actor bearer or ordinary selected tenant. Only server-side code adds the canonical header and overrides `X-Tenant-Id`; Development and browser-readable demo state cannot manufacture assisted context, while legitimate OIDC Support/Admin actors remain backend-authorized. Every protected render status-revalidates state before merchant content, clears malformed/rejected state through assisted-only recovery, and preserves the real actor's OIDC cookies. Server-side parsing keeps actor and effective identities distinct; legacy account, role, and analytics aliases use the actor, while client workspace props contain only the locked effective membership.

## Audit boundary

`Modules/Audit` owns the app-level audit contract and its separate PostgreSQL persistence model. Audit rows contain only bounded internal actor/target user IDs, an optional tenant ID, a fixed allow-listed action and defined outcome, the normalized correlation ID, and a UTC timestamp. Assisted-access rows additionally contain the opaque session ID, bounded operator reason, and UTC expiry required to reconstruct that lifecycle. Membership-administration rows additionally contain the target membership ID and bounded old/new role metadata. The schema has no email, credential, token, cookie, IP, exception, return-URL, claim, or arbitrary-payload field. EF rejects tracked updates/deletes, while PostgreSQL triggers reject update, delete, and truncate statements from any client.

Every model-valid hosted login attempt writes one `auth.login` event after credential evaluation and before an Identity cookie is issued. Accepted credentials use `Succeeded`; unknown, incorrect, pending, disabled, and locked accounts use `Denied`. If persistence fails, a valid login returns the ordinary generic failure and issues no cookie. A denied attempt may already have advanced Identity lockout state before an audit failure; that security state is intentionally not rolled back.

Assisted-access requested, started, denied, expired, and ended actions always carry the real actor, effective target user, tenant, session, bounded reason, and expiry. Tenant-admin handlers continue to use `IAuditEventWriter` with fixed actions and safe metadata; future payload additions require an explicit schema migration and review.

## Billing boundary

`Modules/Billing` owns a provider-neutral local subscription record and PostgreSQL persistence. `Incomplete`, `Trialing`, `Active`, `PastDue`, `Paused`, and `Unpaid` are current states; `Canceled` is terminal, so the database permits a later replacement while preventing two current rows for one tenant. Provider subscription references are unique when present, periods are paired with an exclusive end after the start, and tenant-facing repository reads and updates always include the tenant ID.

The record is the authoritative local input for later entitlement decisions, but this persistence slice does not itself grant access or define grace periods. A future adapter must first verify the provider event, resolve the unique provider/subscription reference, and fetch or normalize the provider's authoritative subscription snapshot. Repeated deliveries then no-op when the normalized snapshot is unchanged; out-of-order deliveries must refresh that snapshot instead of replaying stale event fields. The adapter creates a row only when the provider reference is unknown and otherwise applies a tenant-scoped update, with database uniqueness resolving concurrent delivery races. Local tests and explicit demo seeding require no Stripe credentials or network access. Later bounded issues own event-receipt deduplication, entitlement evaluation, Stripe adapters, webhook reconciliation, and billing UI.

## Local full-stack runtime

Compose provides PostgreSQL and Mailpit for local development. The
`fullstack` profile adds the API and web app. See the
[local development guide](LOCAL-DEVELOPMENT.md) for ports and credentials.

## Database standard

- The default and required relational database for this project is **PostgreSQL**.
- EF Core providers and connection strings should target PostgreSQL by default.
