# Security

## Report a vulnerability

Use GitHub's private vulnerability reporting form once the repository is
published and the form is enabled. If you already have a private maintainer
channel, you can use that instead. Include the affected revision and the
observed behavior. Use fictional data in examples.

## Local and demo configuration

The supplied Compose stack is for local development. It binds the web app,
API, PostgreSQL, and mail viewer to the loopback interface.

Demo mode is opt-in. Use a dedicated database and a dedicated demo password.
Share the password separately with intended reviewers. The sign-in page offers
sample profile emails and leaves the password field empty.

For a real deployment, supply environment-specific secrets and require HTTPS.
Use a private secret store for database credentials, session keys, and
OpenIddict signing and encryption certificates.
