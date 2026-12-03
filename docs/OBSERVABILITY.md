# Backend observability

The API always writes through the standard .NET logging pipeline. Console logging remains available locally. When PostHog environment variables are present, the same structured records are also exported to PostHog Logs through OpenTelemetry Protocol (OTLP) over HTTPS.

The implementation intentionally does not capture request or response bodies, query strings, headers, cookies, authorization values, or exception details in HTTP responses. Request logs contain method, path, status, duration, correlation/trace identifiers, an optional tenant UUID, and a one-way shortened hash of the authenticated user identifier. Health-check paths are excluded from request-completion logs.

Hosted export is closed by default: only the request-completion and sanitized unhandled-error logger categories are sent to PostHog. Other framework and application categories remain available to configured local providers such as the console. Expanding the hosted allowlist requires a privacy review and focused tests.

## Prerequisites and configuration

Set these values in your user or process environment; do not add them to appsettings, Compose files, shell scripts, screenshots, issues, or commits:

- `POSTHOG_PROJECT_TOKEN`: the PostHog project token used by the OTLP receiver.
- `POSTHOG_HOST`: the HTTPS ingestion host for the project's PostHog region.
- `POSTHOG_ENVIRONMENT`: a low-cardinality environment name such as `local`, `staging`, or `production`.

Both the token and host must be set to enable the exporter. When both are absent, the exporter is disabled and console logging continues normally. A partial or invalid configuration fails startup with a message that names only the missing configuration keys.

The exporter requires HTTPS. Plain HTTP is accepted only for a loopback receiver while the API runs in Development, which supports secret-safe local contract testing without weakening shared or production environments.

For the Docker stack, set the variables in the shell that launches Compose, then run:

```powershell
docker compose --profile fullstack up --build
```

Compose passes the values into the API container without storing them in the repository. Prefer a local ignored environment file or the operating system's secret/environment store for repeated use.

## Verification

1. Start the Docker stack with all three variables set.
2. Send a request with a safe correlation ID:

   ```powershell
   Invoke-WebRequest `
     -Uri "http://127.0.0.1:5078/api/tasks" `
     -Headers @{ "X-Correlation-ID" = "local-observability-check" } `
     -SkipHttpErrorCheck
   ```

3. Confirm the response contains `X-Correlation-ID`.
4. In PostHog Logs, filter by `service.name = saas-api` and `deployment.environment.name = local`, then search for the correlation ID. Records also carry severity and OpenTelemetry trace/span identifiers when an ASP.NET activity is active.
5. Stop PostHog export and repeat a request with the variables unset to confirm console-only operation.

Never paste real credentials or captured production records into issues or test fixtures. For an error-path check, use disposable local data and inspect only the structured metadata; the public 500 response must remain generic.

## Cost and retention controls

PostHog Logs usage, retention, and pricing can change. Review the current [PostHog Logs pricing documentation](https://posthog.com/docs/logs/pricing) before enabling a shared or production environment. Keep `POSTHOG_ENVIRONMENT` values bounded, exclude health traffic, and avoid high-cardinality attributes beyond the identifiers needed for debugging. Configure a billing limit in PostHog before production use.

## Rollback and troubleshooting

To disable hosted export, remove `POSTHOG_PROJECT_TOKEN` and `POSTHOG_HOST` from the API environment and restart it. No code or database rollback is required; console logging remains active.

If no records arrive:

1. Verify both variables are available inside the API process without printing their values.
2. Verify `POSTHOG_HOST` is HTTPS and matches the project region.
3. Filter PostHog Logs by the configured environment and `service.name = saas-api`.
4. Check API console output for exporter connectivity errors.

PostHog's PII scrubbing is a secondary safeguard. The application must continue preventing sensitive data from being sent in the first place.
