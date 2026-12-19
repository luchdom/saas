# SaaS Backend Architecture Spec

## 1. Purpose

This specification defines the backend architecture and code organization for the SaaS project.

The project uses a **modular monolith architecture** with **feature-based vertical slices** inside each module.

The goal is to keep the codebase:

- easy to navigate
- easy to scale inside a single deployable service
- friendly to AI-assisted implementation
- strongly separated by module boundaries
- simple and pragmatic, without adopting full DDD complexity

This is not a DDD-first architecture. It is a practical application architecture centered on:

- modules as internal service boundaries
- FastEndpoints for HTTP endpoints
- MediatR for command/query dispatch
- Ardalis.Result for use-case result handling
- EF Core for persistence (PostgreSQL as the standard database provider)
- OpenIddict for authentication and authorization plumbing

---

## 2. Architectural Style

### 2.1 High-level approach

The backend is a single service organized as a modular monolith.

Each module behaves similarly to an internal microservice, owning:

- its business/app models
- its use cases
- its persistence layer
- its repository implementations
- its reusable module-specific services

Modules must be isolated by code structure and ownership, even though they are deployed together.

### 2.2 Core architectural principles

1. **Module-first organization**\
   Business areas are organized into modules such as Auth, Tenants, Memberships, Billing, Catalog, and Orders.

2. **Use-case-first implementation inside modules**\
   Each use case has its own folder containing its endpoint, request, command/query, handler, and response.

3. **Module-local persistence**\
   Each module has its own Data folder. Persistence concerns stay inside the owning module.

4. **Clear separation between app model and persistence model**\
   The business/app model is different from the EF Core persistence model.\
   Example: `Membership` is the app model and `MembershipEntity` is the database model.

5. **Shared services only when actually reused**\
   Services are not created per use case by default. Use-case logic belongs primarily in handlers. Services should exist only when logic is shared across multiple handlers.

6. **Infrastructure is cross-module only**\
   Shared technical integrations such as email, storage, caching, OpenIddict configuration, and message bus adapters live in Infrastructure. Module-specific EF repositories and entities do not belong there.

7. **Pragmatism over ceremony**\
   Avoid unnecessary layers, abstractions, and patterns. Prefer explicit names and direct flows.

---

## 3. Technology Decisions

### 3.1 HTTP layer

FastEndpoints is used as the HTTP API layer. Controllers are not used. Each endpoint is implemented as a FastEndpoints endpoint class.

Define each application request DTO bound by FastEndpoints as a top-level record class.
Use a case-sensitive `Request` suffix and put the declaration in its matching
file, such as `CreateTaskRequest.cs`. Framework empty requests and scalar
route or query parameters can use their existing paths.

Concrete FastEndpoints live in `Modules/<Module>/<UseCase>/`. Name the class
and file `<UseCase>Endpoint` and `<UseCase>Endpoint.cs`, and use the namespace
`SaaS.Modules.<Module>.<UseCase>`. Application-owned response DTOs bound by an
endpoint are top-level record classes ending in `Response`, each in a file
named for the type. For collection responses this rule applies to the element
DTO. The contract comes from the endpoint's declared bindings, including
inherited bindings. Framework empty markers and responses written by protocol
middleware such as OpenIddict have no application DTO to check.

Each handwritten `.cs` file under `src/SaaS` may declare at most one top-level
class or record class. Build output and source marked as generated are outside
this rule. The [architecture tests](QUALITY.md#architecture-tests) enforce these
rules.

### 3.2 Application dispatch

MediatR is used for command/query dispatch. Endpoints should call MediatR using commands or queries. Handlers are the primary use-case execution units.

Declare each concrete MediatR request as a top-level record class in its
matching file. Use the case-sensitive suffix `Command` for a state change and
`Query` for a read. Give each message exactly one handler implementing its
closed `IRequestHandler` contract. Put both in `Modules/<Module>/<UseCase>/`
and its matching namespace. Replace the message suffix with `Handler` for the class
and filename, such as `RegisterAccountCommand` and `RegisterAccountHandler`
in the `Register` slice. A runtime behavior test can verify a query leaves
business state intact.

### 3.3 Result handling

Ardalis.Result is the standard handler return type. Handlers should return `Result<T>` or `Result`. Endpoints should map Ardalis results to HTTP responses using a shared mapper.

### 3.4 Persistence

EF Core is used for persistence with PostgreSQL as the standard database engine/provider. Each module owns its persistence implementation in its own Data folder. Each module may have its own DbContext. Multiple DbContexts may target the same physical database if desired.

### 3.5 Authentication and authorization

OpenIddict is used for authentication and token infrastructure.

- Auth-related business flows belong to the `Auth` module.
- OpenIddict framework wiring belongs to `Infrastructure/Authentication`.

---

## 4. Solution Structure

```text
src/
└── SaaS/
    ├── Modules/
    │   ├── Auth/
    │   ├── Tenants/
    │   ├── Memberships/
    │   ├── Billing/
    │   ├── Catalog/
    │   ├── Orders/
    │   └── Tasks/
    │
    ├── Infrastructure/
    │   ├── Authentication/
    │   ├── Email/
    │   ├── Storage/
    │   ├── Payments/
    │   ├── Messaging/
    │   ├── Caching/
    │   └── Time/
    │
    ├── Shared/
    │   ├── Configuration/
    │   ├── Results/
    │   ├── Behaviors/
    │   ├── Exceptions/
    │   ├── Constants/
    │   └── Extensions/
    │
    ├── Program.cs
    └── appsettings.json
```

---

## 5. Module Structure Standard

Each module should be structured like this:

```text
Modules/
  Memberships/
    Membership.cs
    MembershipStatus.cs
    MembershipErrors.cs
    IMembershipRepository.cs

    GetMembership/
      GetMembershipEndpoint.cs
      GetMembershipRequest.cs
      GetMembershipQuery.cs
      GetMembershipHandler.cs
      GetMembershipResponse.cs

    GetMemberships/
      ...

    CreateMembership/
      ...

    CancelMembership/
      ...

    Data/
      Entities/
        MembershipEntity.cs
      Configurations/
        MembershipEntityConfiguration.cs
      Repositories/
        MembershipRepository.cs
      Mappers/
        MembershipDataMapper.cs
      MembershipsDbContext.cs

    Services/
      MembershipPermissionService.cs
```

### 5.1 Module root

The module root contains module-wide app/business concepts.

Examples:

- main app/domain models
- enums
- module-wide errors
- repository interfaces
- shared module contracts

Allowed examples:

- `Membership.cs`
- `MembershipStatus.cs`
- `MembershipErrors.cs`
- `IMembershipRepository.cs`

Do not place use-case DTOs, handlers, or EF entities in the module root.

### 5.2 Use-case folders

Each use case must have its own folder.

Typical contents:

- endpoint
- request
- validator, when applicable
- command or query
- handler
- response

Example:

```text
CreateMembership/
  CreateMembershipEndpoint.cs
  CreateMembershipRequest.cs
  CreateMembershipValidator.cs
  CreateMembershipCommand.cs
  CreateMembershipHandler.cs
  CreateMembershipResponse.cs
```

This is the main implementation pattern for the project.

### 5.3 Data folder inside each module

Each module owns its persistence implementation.

`Data/` may contain:

- EF Core entities
- EF Core configurations
- repository implementations
- data mappers
- module-specific DbContext

Example:

```text
Data/
  Entities/
    MembershipEntity.cs
  Configurations/
    MembershipEntityConfiguration.cs
  Repositories/
    MembershipRepository.cs
  Mappers/
    MembershipDataMapper.cs
  MembershipsDbContext.cs
```

### 5.4 Services folder inside each module

Use `Services/` only for reusable module logic shared across multiple use cases.

Examples:

- permission evaluation
- pricing logic
- reusable policy logic
- reusable claim-building logic

Do not create a service just because there is a use case. Handlers are the primary execution unit.

---

## 6. Standard Request Flow

The standard backend flow is:

```text
FastEndpoint
  -> MediatR Command/Query
  -> Handler
  -> Module repository interface
  -> Module repository implementation
  -> Ardalis.Result returned by handler
  -> Shared FastEndpoints result mapper
  -> HTTP response
```

### 6.1 Endpoint responsibilities

Endpoints should:

- receive and validate HTTP input
- create commands/queries
- call MediatR
- map handler result to HTTP response

Endpoints should not contain business logic.

### 6.2 Handler responsibilities

Handlers should:

- execute the use case
- coordinate repository access
- call reusable module services when needed
- return Ardalis.Result

Handlers are the main application logic layer.

### 6.3 Repository responsibilities

Repositories should:

- encapsulate database access
- map between app models and EF entities
- remain module-specific

Repositories should not contain API concerns.

---

## 7. Model Separation Rules

### 7.1 Business/app model

Business/app models live at the module root.

Examples:

- `Membership`
- `Invoice`
- `Order`
- `User`

These models represent the application-facing meaning of the module.

### 7.2 Persistence model

Persistence models live in `Data/Entities`.

Examples:

- `MembershipEntity`
- `InvoiceEntity`
- `OrderEntity`
- `UserEntity`

These models are specific to EF Core and database persistence.

### 7.3 Mapping rules

Mappings between app models and persistence models should happen inside the module's `Data/Mappers` folder or within repository implementations where appropriate.

Example:

- `MembershipDataMapper`

The project intentionally separates:

- app/business model
- database/persistence model

This separation is required.

---

## 8. Auth and OpenIddict Structure

Authentication is both a module and a cross-cutting infrastructure concern.

### 8.1 Auth module

`Modules/Auth` owns account data and application behaviors. It does not expose a browser-facing JSON password-login API.

Examples:

- get current profile
- registration
- email verification
- invitation
- password reset
- claims and account-status rules

Auth module example:

```text
Modules/
  Auth/
    AuthUser.cs
    AuthErrors.cs
    IAuthUserRepository.cs

    RegisterAccount/
      RegisterAccountCommand.cs
      RegisterAccountHandler.cs

    VerifyEmail/
      VerifyEmailCommand.cs
      VerifyEmailHandler.cs

    ResetPassword/
      ResetPasswordCommand.cs
      ResetPasswordHandler.cs

    Me/
      GetMyProfileEndpoint.cs
      GetMyProfileQuery.cs
      GetMyProfileHandler.cs
      GetMyProfileResponse.cs

    Data/
      Entities/
        AuthUserEntity.cs
      Configurations/
      Repositories/
      Mappers/
      AuthDbContext.cs

    Services/
      AuthClaimsService.cs
```

Application commands may be invoked by the authorization server's Razor Pages. FastEndpoints remain the convention for resource APIs such as profile reads; interactive account pages are not reimplemented as JSON credential endpoints.

### 8.2 Authentication infrastructure

`Infrastructure/Authentication` owns framework and shared authentication plumbing.

The implemented Identity foundation uses string-key `AuthUserEntity` and `AuthRoleEntity`
records in the module-owned `AuthDbContext`, alongside but distinct from OpenIddict
protocol records. Email and normalized email are required, and the database enforces
unique normalized email. Framework configuration owns password hashing, token providers,
lockout, the secure application cookie, security-stamp validation, and status-aware
sign-in/cookie rejection. `Modules/Auth` owns the separate `AuthUser` business model and
claims/account-status rules. The authorization server now hosts the login and registration
Razor Pages: login creates the Identity cookie and resumes the validated authorization
request, while registration creates a pending unverified account without signing it in.
Registration transactionally records a module-owned verification-delivery request and
persisted per-account resend cooldown; the HTTP request never calls the email provider.
A hosted worker atomically claims due outbox rows, then generates the expiring Identity
token, builds the link from the canonical HTTP(S) issuer, renders it, and sends through
the provider-neutral email abstraction. Claims have bounded leases and send duration;
failures use finite exponential retries, and completed rows retain a non-sensitive
outcome. A failed, exhausted, or disabled delivery leaves the account pending. Model-valid
registration responses remain neutral and minimum-duration, existing-account paths do
equivalent password-hashing work, and an IP fixed-window limit plus the persisted
cooldown bounds probes and resend abuse. The server-rendered verification page requires
an explicit anti-forgery-protected POST so mail scanners cannot activate the account by
fetching the link. Identity persists confirmation and the `Pending` to `Active` transition
together; invalid, expired, modified, and replayed links share one generic failure.
Logs omit query strings, links, recipients, credentials, tokens, and message bodies. The Next.js callback/session boundary remains separate work.

Password recovery follows the same server-owned boundary. A minimum-duration, rate-limited
request handler returns one neutral response and queues only active confirmed accounts
behind an in-process five-minute cooldown. The bounded queue prevents provider latency
from disclosing account existence and retries delivery finitely, but it is intentionally
lossy on restart or saturation; users can request another link. Reset links are generated
with the Identity password-reset provider, pages are non-cacheable and no-referrer, and
only an anti-forgery-protected POST may change the framework-hashed password. Success
rotates the security stamp and revokes the user's OpenIddict authorizations. Identity
cookies fail their next stamp validation, refresh tokens are rejected, and self-contained
access tokens remain valid until expiry.

Examples:

- ASP.NET Core Identity user, role, cookie, and sign-in configuration
- OpenIddict configuration
- server and validation setup
- claims/scope setup
- current user accessor
- authorization policy handlers
- auth seeding/setup utilities

Example:

```text
Infrastructure/
  Authentication/
    OpenIddict/
      OpenIddictConfiguration.cs
      OpenIddictSeeder.cs
      OpenIddictScopeSetup.cs
    CurrentUser/
      CurrentUserAccessor.cs
    Authorization/
      PermissionPolicyProvider.cs
      ScopeRequirementHandler.cs
```

Rule:

- app-level auth behavior goes in `Modules/Auth`
- framework-level auth setup goes in `Infrastructure/Authentication`
- interactive browser account UI is hosted by the authorization server as Razor Pages, normally under `Areas/Identity/Pages/Account`

### 8.3 Interactive browser authentication

The web client uses OAuth 2.0 / OpenID Connect Authorization Code + PKCE:

1. Next.js creates `state`, `nonce`, a PKCE verifier, and challenge, then redirects the browser to `/connect/authorize`.
2. The authorization server checks its ASP.NET Core Identity application cookie.
3. If the user is not authenticated, the authorization server redirects to its server-rendered `/Account/Login` page while preserving the authorization return URL.
4. The login form posts credentials and an anti-forgery token only to the authorization server. A successful sign-in creates the Identity application cookie and resumes `/connect/authorize`.
5. OpenIddict returns an authorization code to the registered Next.js callback.
6. The Next.js server exchanges the code and PKCE verifier at `/connect/token`, validates `state` and `nonce`, and stores session material in secure HTTP-only cookies.
7. Resource APIs receive bearer access tokens and never receive user passwords.

Registration, email verification, forgot-password, and reset-password screens follow the same ownership boundary: they are server-rendered account pages on the authorization server. Next.js may link or redirect to them but does not proxy credentials through application APIs.

The token endpoint is a protocol endpoint for code exchange and refresh. It is not a password-login API.

### 8.4 Prohibited authentication shortcuts

- no Resource Owner Password Credentials flow
- no JSON password-login endpoint for the Next.js browser client
- no custom short-lived "login ticket" used to bridge password validation into PKCE
- no password, verification token, reset token, authorization code, or refresh token in browser-readable storage or logs
- no automatic user issuance from `/connect/authorize` outside an explicit Development-only fallback

Published demo mode is an explicit, fail-closed operating mode controlled by the canonical `SAAS_DEMO_MODE` deployment value shared by the API and web processes. It is disabled when the value is absent or `false`; invalid values and an enabled mode without a policy-compliant `SAAS_DEMO_PASSWORD` fail startup validation. A validated embedded core manifest supplies the fixed server-owned profile catalog. Its public selector contains exactly deterministic User, Support, and Admin operator profiles in that order, while non-selector User fixtures cover tenancy and denial behavior. Auth-owned seeding reconciles Identity records and platform roles, Tenants owns tenant records, Memberships owns tenant-membership records, Billing owns the provider-free subscription, and Tasks owns its feature manifest and writes. No browser input defines an identity, membership, or role.

Demo accounts still sign in through the normal Identity cookie and Authorization Code + PKCE flow. Enabling demo mode suppresses Development debug headers and does not enable automatic token issuance, password JSON endpoints, or arbitrary profile selection. Hosted registration remains available and requires email verification. Use fictional addresses when testing registration in the demo. Disabling the mode rejects catalog users at sign-in, claims creation, cookie validation, application access, and authorization-code or refresh-token exchange, even when deterministic rows remain in the isolated database. Published migration and seed setup is serialized across replicas with a PostgreSQL advisory lock. Both the authorization UI and Next.js shell visibly label demo behavior; the deployment must use disposable storage with no customer or sensitive data.

### 8.5 Support/Admin assisted access

Support/Admin assisted access is an explicit, short-lived authorization context, not unrestricted impersonation. Only active Support and Admin actors may start it, their persisted role must match the authenticated context, and the actor's actual role remains intact. The effective account must be an active User with a membership row in the selected active tenant. The context carries at least:

- platform actor ID and actual platform role
- effective user ID
- tenant ID
- required reason
- assisted-session ID and expiry

Actor and effective-user identities remain separate in current-user accessors, authorization, structured logs, and immutable audit events. Effective permissions are capped by the target user's tenant permissions and exclude platform administration, billing administration, role mutation, credential/token access, and nested assisted access.

The HTTP transport requires the actor's original OpenIddict validation bearer token and one canonical opaque `X-Assisted-Access-Session` reference. Middleware resolves and revalidates the actor, target, tenant, and membership before endpoint authorization; cookie and development debug-header identities cannot activate this transport. Tenant/target discovery, start, status, and exit are bounded FastEndpoints/MediatR slices. Status and current-user responses expose separate safe actor/effective/session/tenant state for a persistent frontend banner and explicit exit, but never expose the operator reason. Requested, started, denied, expired, and ended outcomes are audited. Missing, expired, ended, malformed, wrong-actor, or otherwise unauthorized contexts fail closed.

---

## 9. Infrastructure Rules

Infrastructure is reserved for cross-module technical integrations.

It should contain implementations shared across multiple modules and primarily framework or external-system related.

Examples:

- authentication plumbing
- email sending
- file storage
- payment provider adapters
- caching adapters
- message bus adapters
- time/system abstractions

Example structure:

```text
Infrastructure/
  Authentication/
  Email/
  Storage/
  Payments/
  Messaging/
  Caching/
  Time/
```

### 9.1 What belongs in Infrastructure

- OpenIddict configuration
- email provider integration
- storage provider integration
- Stripe or other payment gateway integration
- RabbitMQ or other event bus integration
- Redis caching integration
- clock/time implementation
- current user access abstraction implementation

### 9.2 What does not belong in Infrastructure

- module-specific EF entities
- module-specific repositories
- module-specific DbContexts
- module-specific handlers
- endpoint DTOs
- module business rules

Module-local persistence must stay in the module's `Data/` folder.

---

## 10. Shared Rules

Shared contains app-wide reusable pieces not owned by a single module.

Examples:

- typed configuration objects and startup validation helpers
- Ardalis.Result to FastEndpoints response mapper
- MediatR pipeline behaviors
- common exceptions
- small shared constants
- extensions

Example structure:

```text
Shared/
  Configuration/
    DatabaseOptions.cs
    ApplicationOptions.cs
  Results/
    FastEndpointsResultMapper.cs
    ResultExtensions.cs
  Behaviors/
    LoggingBehavior.cs
    TransactionBehavior.cs
    AuthorizationBehavior.cs
  Exceptions/
    AppException.cs
  Constants/
  Extensions/
```

### 10.1 Result mapping

The project should include a shared result mapper that translates Ardalis.Result into FastEndpoints responses.

Handlers must remain HTTP-agnostic. Endpoints should rely on a shared mapper to send consistent responses.

### 10.2 Validated demo/reference manifests

Deterministic demo/reference input is reviewed, schema-versioned, non-secret JSON embedded into the API assembly from compile-time-known resource names. `Shared/Configuration/DemoData` may own only the generic envelope and core catalog types, strict loading, schema/structure/cross-reference validation, profile-catalog projection, and orchestration contracts. It must not accept configuration paths, arbitrary streams, request bodies, uploads, or mounted files, and it must not own feature entities, repositories, DbContexts, mapping, or writes.

Each participating module owns its feature manifest and typed catalog when needed, its module-specific validator, its mapping to module entities, and its idempotent seeder. The shared orchestrator loads the core catalog, runs every registered validator, and only then resolves and invokes module seeders. OpenIddict client and scope setup remains typed authentication plumbing outside the manifests.

A future module participates through this contract:

1. own a versioned JSON resource under the module's `Data/DemoData/Manifests/` folder;
2. embed only its fixed assembly resource name;
3. implement and register typed module validation and `IPublishedDemoManifestSeeder` mapping/writes;
4. define immutable ownership keys and the limited mutable fields reconciliation may update; and
5. test strict resource loading, invalid references, first/repeated seed, approved updates, conflicts, unrelated-row preservation, and validation-before-write behavior.

Feature records never move into the core manifest or shared persistence. Mutable sample/reference rows must not use EF Core `HasData`, because fixture edits would become migration data operations; use reviewed module-owned reconciliation instead. Historical model-seed migrations remain historical evidence and are not rewritten. Manifests are not a production import mechanism or a runtime editor, and they never contain passwords, tokens, certificates, connection strings, provider identifiers, or other secrets.

---

## 11. Naming Conventions

Use explicit file names.

### 11.1 Use-case files

Use-case files must be named after the use case.

Examples:

- `GetMembershipEndpoint.cs`
- `GetMembershipRequest.cs`
- `GetMembershipQuery.cs`
- `GetMembershipHandler.cs`
- `GetMembershipResponse.cs`

### 11.2 Commands vs queries

Use:

- `Command` for state-changing operations
- `Query` for read operations

Examples:

- `CreateMembershipCommand`
- `CancelMembershipCommand`
- `GetMembershipQuery`
- `GetMembershipsQuery`

### 11.3 Persistence types

Persistence types must clearly indicate database role.

Examples:

- `MembershipEntity`
- `MembershipEntityConfiguration`
- `MembershipRepository`
- `MembershipDataMapper`

### 11.4 Interfaces

Interfaces should be explicit and module-oriented.

Examples:

- `IMembershipRepository`
- `IAuthUserRepository`
- `IRefreshTokenRepository`
- `IFileStorage`
- `IEmailSender`

---

## 12. Initial Modules

The architecture should start with the following initial backend modules.

### 12.1 Auth

Responsibilities:

- login
- logout
- refresh token
- current user/profile retrieval
- account and session flows

### 12.2 Tenants

Responsibilities:

- tenant retrieval and current-tenant resolution
- tenant-aware access conventions
- tenant status logic

### 12.3 Memberships

Responsibilities:

- tenant membership app models and PostgreSQL persistence
- bounded tenant membership listing and account search
- adding or reactivating existing active User accounts
- Owner/Admin/Member role changes with optimistic concurrency
- membership deactivation and final-owner protection
- real-actor authorization and immutable accepted/denied audit coordination
- transaction-scoped PostgreSQL authority locking across tenant, account, role-assignment, membership, and audit state

### 12.4 Billing

Responsibilities:

- provider-neutral tenant subscription state
- normalized subscription lifecycle and provider identifiers
- locally evaluated plans and entitlements
- idempotent mapping of verified provider events
- billing status and administration reads

Stripe is the MVP hosted commerce provider. Checkout and Customer Portal own payment UX; `Infrastructure/Payments` owns the Stripe SDK, signature verification, and provider adapters. `Modules/Billing` owns application models, persistence, lifecycle rules, and entitlement decisions and must not depend on Stripe SDK types.

Normal application requests evaluate local subscription and entitlement state rather than calling Stripe. Local development, tests, and published demo mode remain functional without provider credentials or network access.

### 12.5 Catalog

Responsibilities:

- tenant-authorized active catalog reads for Products, Services, Contracts, and Gift Cards
- deterministic PostgreSQL full-text and trigram-ranked search and pagination
- availability, payable amount, media, and metadata projections for Sell
- tenant-scoped catalog item and tax-rate data for Orders quotes
- module-owned deterministic published-demo reconciliation with a zero-write disabled guard
- manager-owned product, service, and tax-rate maintenance

### 12.6 Orders

Responsibilities:

- one active draft and a set of parked tickets per authorized register
- server calculations for item prices, tax, tips and totals
- latest-quote review and correction of unavailable lines
- versioned commands, retry receipts and atomic register swaps
- module-owned PostgreSQL persistence and coordinated audit writes

Orders uses application contracts to read the authorized shop, catalog
prices and picker choices. Its persistence stays in the Orders module.
The architecture guide documents the API and register access rules.
[Current Sale and parked tickets](ARCHITECTURE.md#current-sale-and-parked-tickets)

### 12.7 Tasks

Responsibilities:

- act as the reference vertical-slice example for the repo
- prove the FastEndpoints -> MediatR -> Handler -> Repository -> Result flow
- provide deterministic local data and a low-risk example module for future contributors and agents

These modules are initial examples and may evolve as the SaaS scope expands.

---

## 13. Architectural Guardrails

The following rules are mandatory.

1. Do not introduce controllers.
2. Do not organize the project by technical layer first.
3. Do not place all requests in a global Requests folder.
4. Do not place all handlers in a global Handlers folder.
5. Do not place all repositories in a global repository folder.
6. Do not use EF entities as app/business models.
7. Do not place module-specific persistence inside global infrastructure.
8. Do not create services per use case by default.
9. Do not introduce DDD-heavy abstractions unless there is a concrete need.
10. Keep modules cohesive and internally owned.

---

## 14. Example Final Shape

```text
src/
└── SaaS/
    ├── Modules/
    │   ├── Auth/
    │   ├── Memberships/
    │   ├── Billing/
    │   ├── Catalog/
    │   └── Orders/
    │
    ├── Infrastructure/
    │   ├── Authentication/
    │   ├── Email/
    │   ├── Storage/
    │   ├── Payments/
    │   ├── Messaging/
    │   ├── Caching/
    │   └── Time/
    │
    ├── Shared/
    │   ├── Results/
    │   ├── Behaviors/
    │   ├── Exceptions/
    │   ├── Constants/
    │   └── Extensions/
    │
    ├── Program.cs
    └── appsettings.json
```

---

## 15. Final Decision Summary

This SaaS backend will use:

- a modular monolith
- module-first structure
- use-case folders inside modules
- FastEndpoints for HTTP APIs
- MediatR for commands and queries
- Ardalis.Result for use-case result handling
- module-local Data folders for EF Core persistence (PostgreSQL standard)
- separate app model and EF persistence model
- Infrastructure only for shared cross-module technical integrations
- OpenIddict split between Auth module behavior and shared authentication plumbing

This is the standard architecture for the project and should be followed consistently unless a concrete and documented reason justifies an exception.
