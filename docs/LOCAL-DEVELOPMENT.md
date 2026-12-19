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

## Provision the first POS shop

Run the API migrations and use a database reserved for real shop accounts.
In local full-stack Compose, the API applies migrations on startup. Register
the first owner through the public landing page and verify their email before
provisioning. Use an active ordinary Identity account. The operator runs the
command from the API deployment with access to its database.

Export the following values from an ignored environment file. These examples
are fictional.

```sh
export PosShopProvisioning__TenantSlug=pilot-shop
export PosShopProvisioning__TenantName='Pilot Shop'
export PosShopProvisioning__OwnerEmail=owner@example.test
export PosShopProvisioning__LocationName='São Paulo Centro'
export PosShopProvisioning__RegisterName='Register 1'
export PosShopProvisioning__PricingMode=inclusive

docker compose --profile fullstack run --rm --no-deps \
  -e PosShopProvisioning__TenantSlug -e PosShopProvisioning__TenantName \
  -e PosShopProvisioning__OwnerEmail -e PosShopProvisioning__LocationName \
  -e PosShopProvisioning__RegisterName -e PosShopProvisioning__PricingMode \
  api --provision-pos-shop
```

Use `exclusive` when tax is added to the entered price. The pilot selects
the location's mode at setup. For a host running the API project directly,
use `dotnet run --project src/SaaS/SaaS.csproj -- --provision-pos-shop` with
the same API configuration and environment.

The command reports a JSON status and correlation ID. `created` and
`already_configured` exit successfully and include the shop IDs. The exact
same configuration and eligible owner return the same IDs on replay. An
existing slug with a different configuration or owner returns a conflict.
Check the reported status and active database before retrying. The command
keeps credentials and email out of its result. Provision, migrate, and seed
are separate invocations.

Sign in as the verified owner and open the shop in Sell. The location and
register appear under New Sale. In **Catalog**, open **Tax rates**, add a named
rate and assign it when adding a product, gift set or one-off service. At 10%,
R$100 entered displays as R$100 in inclusive mode and R$110 in exclusive
mode. Return to Sell to find the product. Archive it in Catalog to withdraw
it from Sell. An Owner or Admin can manage the catalog. Give cashier accounts
the Member role in the existing membership administration screen.

## Use fictional demo data

Use a separate Compose project and a fresh database for demo data. Stop the
regular local stack first so both stacks do not try to use the same ports.

1. Copy the environment example to a separate ignored file such as `.env.demo`.
2. Generate a new database password and session secret for the demo.
3. Set `SAAS_DEMO_MODE=true` and supply a distinct `SAAS_DEMO_PASSWORD` with at
   least 12 characters, including uppercase, lowercase, a digit, and a symbol.
4. Set `SAAS_DEMO_AUTOFILL=true` so that picking a demo profile fills both
   sign-in fields. Every visitor to the sign-in page receives the demo
   password, so use a disposable one.
   Use the default setting when the operator provides the password separately.
5. Start the demo with the command below. Choose a demo profile and sign in.

```sh
docker compose -p saas-pos-demo --env-file .env.demo --profile fullstack up --build
```

Choose **Demo User** and open **Example Retail** to use the São Paulo
register. Nine products, including salon retail items, and a service are
ready to sell. The demo register uses tax-inclusive prices. The sample Owner can
manage the catalog and staff. Keep the sample database isolated from real
tenants and share the password only with intended users.

To manage staff in the demo, sign in as **Demo User**, use the business
menu to switch to **SaaS Starter Demo**, and choose **Staff** in the
workspace navigation. Staff is available to a shop Owner or Admin at
`/staff`. Demo User has the Member role in Example Retail.

A shop Owner can change a person's role in **Membros** at `/members`.
Shop Admins can add or remove Members. Page access uses the role in the
selected shop.

## Stop the stack

Use the same project name and environment file you used for startup.

```sh
docker compose --profile fullstack down
docker compose -p saas-pos-demo --env-file .env.demo --profile fullstack down
```

Compose keeps each project's database volume when it stops. Keep the matching
database password for an existing volume.
