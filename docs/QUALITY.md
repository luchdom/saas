# Quality checks

The GitHub Actions workflow runs on GitHub-hosted runners. It uses a read-only
repository token and checks pull requests and pushes to `main`.

## Architecture tests

Use the .NET 10 SDK. Tests cover module boundaries, use-case placement, and
application and persistence model separation.

Run the full backend suite on Linux. The production-certificate tests use
ephemeral PFX imports, which macOS does not support. The hosted workflow runs
all backend suites on Linux.

```sh
dotnet restore SaaS.sln --source https://api.nuget.org/v3/index.json -p:NuGetAuditMode=all
dotnet build SaaS.sln --no-restore
dotnet test tests/SaaS.Architecture.Tests --no-build
dotnet test tests/SaaS.Behavioral.Tests --no-build
```

## PostgreSQL integration tests

After building the solution, run the integration helper with Docker and
PowerShell 7 available. It provisions its own PostgreSQL 16 container, binds
its port to loopback, and removes its resources when the run finishes.

```sh
pwsh -NoProfile -File scripts/test-integration.ps1 -NoBuild
```

## Web checks

Use Node.js 22. The build runs checks for sign-in, development sessions, the
theme, and the workspace surfaces.

```sh
cd apps/web
npm ci --ignore-scripts --no-audit --no-fund
npm audit
npm run build
```

The lockfile includes a Next.js-scoped PostCSS override for a security update.
When updating Next.js, audit the new lockfile to see whether the upstream
package resolves to a patched PostCSS version.
