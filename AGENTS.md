# Repository guidance

Use [the backend architecture spec](docs/SaaS-Backend-Architecture-Spec.md)
for boundaries and [the quality guide](docs/QUALITY.md) for validation.

- Keep module code in feature-based vertical slices. Modules own EF Core
  entities, contexts, and repositories.
- Use FastEndpoints, MediatR, and Ardalis.Result for APIs. Razor Pages own
  interactive Identity views.
- Keep Authorization Code with PKCE for browser sign-in. Resolve membership and
  permissions on the server before reading or changing tenant data.
- Preserve the separate actor and effective identities during assisted access.
- Keep sample data fictional and keep credentials out of source, images, and
  logs. Use the ignored environment file for local credentials.
- Update the relevant repository docs when setup, behavior, or checks change.
