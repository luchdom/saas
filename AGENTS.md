# Repository guidance

| Work | Read first |
| --- | --- |
| Change what the POS does | [Product requirements](docs/PRD.md) |
| Change a POS screen or control | [Aura design system and catalogue](docs/DESIGN_SYSTEM.md) |
| Change data, modules or access | [Application boundaries](docs/ARCHITECTURE.md) and the [backend architecture spec](docs/SaaS-Backend-Architecture-Spec.md) |
| Set up the shop, run or verify the app | [Local development](docs/LOCAL-DEVELOPMENT.md) and [quality checks](docs/QUALITY.md) |
| Pick up unfinished review work | [Open follow-ups](docs/TODO.md) |

Trace the relevant screens and click handlers in the owner's POS prototype
before choosing new behavior. Compare the flow in a browser and check shared
controls in the development-only catalogue before composing screens.

- Keep module code in feature-based vertical slices. Modules own EF Core
  entities, contexts, and repositories.
- Use FastEndpoints, MediatR, and Ardalis.Result for APIs. Razor Pages own
  interactive Identity views.
- Keep Authorization Code with PKCE for browser sign-in. Resolve membership and
  permissions on the server before reading or changing tenant data.
- Preserve the separate actor and effective identities during assisted access.
- Keep sample data fictional and keep credentials out of source, images, and
  logs. Use the ignored environment file for local credentials.
- Keep the PRD current when release scope and acceptance change.
- Use the [shared signed-in layout](docs/DESIGN_SYSTEM.md#signed-in-layout)
  for the sidebar and top bar. Reuse page components and keep route loading
  and error feedback inside the main content area.
- Update the design system and runnable examples together when shared
  components, states or interaction rules change.
- Keep architecture and setup instructions current when module boundaries,
  permissions, persistence or checks change.
