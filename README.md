# SaaS POS

A reference retail workspace built with Next.js, ASP.NET Core, and PostgreSQL.
The sample includes POS shop setup, catalog and product tax management, tenant
membership administration, Identity sign-in, and audited support access.

## Run locally

Copy the environment example and generate two independent values.

```sh
cp .env.example .env
openssl rand -hex 32
openssl rand -hex 32
```

Set `SAAS_DB_PASSWORD` and `SAAS_SESSION_SECRET` in `.env`, then start the
development stack with Docker Compose.

```sh
docker compose --profile fullstack up --build
```

Open [the workspace](http://127.0.0.1:3000/). Mailpit shows verification emails
at [the local inbox](http://127.0.0.1:8025/).

See [local development](docs/LOCAL-DEVELOPMENT.md) for sample accounts,
alternative ports, and cleanup. See [quality checks](docs/QUALITY.md) for the
build, tests, and dependency audits.

## Project guides

- [First counter-sale requirements](docs/PRD.md)
- [Aura design system and the component catalogue](docs/DESIGN_SYSTEM.md)
- [Application boundaries](docs/ARCHITECTURE.md)
- [Backend conventions](docs/SaaS-Backend-Architecture-Spec.md)
- [Observability](docs/OBSERVABILITY.md)
- [Security reporting](SECURITY.md)

## Licensing

The project source and original design are licensed under the
[Apache License 2.0](LICENSE). The Feather icons retain their
[MIT license](THIRD-PARTY-NOTICES.md#feather-icons).

Dependencies retain their own licenses, including
[MediatR 12.5.0 under Apache-2.0](https://github.com/LuckyPennySoftware/MediatR/releases/tag/v12.5.0).
