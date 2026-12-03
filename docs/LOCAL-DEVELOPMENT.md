# Local development

## Start the stack

Install Docker with the Compose plugin. Follow the
[quick start](../README.md#run-locally) to configure the ignored `.env` file.
Generate hexadecimal values so the database password works as part of the
local connection string.

The stack publishes these services on loopback.

| Service | Address |
| --- | --- |
| Web app | `http://127.0.0.1:3000/` |
| API | `http://127.0.0.1:5078/` |
| Mailpit inbox | `http://127.0.0.1:8025/` |
| PostgreSQL | `127.0.0.1:5433` |

If port 3000 is occupied, set `SAAS_WEB_PORT` in `.env` before starting the
stack and open that port. Compose applies the same port to the identity
callback, sign-out redirect, and web listener.

To check startup, open the web app and follow **Sign in**. The authorization
server hosts sign-in and registration. For a new local account, use the
message in Mailpit to verify its email.

## Use fictional demo data

Use a separate Compose project and a fresh database for demo data. Stop the
regular local stack first so both stacks do not try to use the same ports.

1. Copy the environment example to a separate ignored file such as `.env.demo`.
2. Generate a new database password and session secret for the demo.
3. Set `SAAS_DEMO_MODE=true` and supply a distinct `SAAS_DEMO_PASSWORD` with at
   least 12 characters, including uppercase, lowercase, a digit, and a symbol.
4. Start the demo with the command below. Choose a demo profile on the sign-in
   page and enter the demo password you configured.

```sh
docker compose -p saas-pos-demo --env-file .env.demo --profile fullstack up --build
```

The demo includes sample Admin and Support accounts. Keep the sample database
isolated from real tenants and share the password only with intended users.

## Stop the stack

Use the same project name and environment file you used for startup.

```sh
docker compose --profile fullstack down
docker compose -p saas-pos-demo --env-file .env.demo --profile fullstack down
```

Compose keeps each project's database volume when it stops. Keep the matching
database password for an existing volume.
