# SMTP, Docker, and API parity
Branch: `feat/delivery-parity` from `11794eb`. Delivery: local branch only (`ask-on-risk`). Runner: TUnit and Docker Compose.
Forecast: approximately 450–600 authored changed lines across three work units.

## Specs
- S1: **SMTP:** add the MailKit adapter, with 2 s timeouts, while retaining console delivery in development and tests and using Mailpit in Docker.
- S2: **Docker:** multi-stage .NET 10 build, non-root runtime, Compose with PostgreSQL 17 and Mailpit, and compact JSON logs in Docker.
- S3: **Parity details:** `GET /api/status`, `X-Trace-Id` request/response header, and demonstration data in a separate DbUp script set enabled by configuration. Reference: Java `900131a`.
- S4: Work in an isolated worktree. Do not integrate into `main` or publish.

## Tasks
- T1 · S1 · inline · `1a70786`; focused 3/3; risk item 5 (MailKit dependency)
- T2 · S2 · inline · `9020ef8`; Compose config, container build, and runtime smoke green; risk item 5 (container delivery)
- T3 · S3 · inline · `378ba98`; focused HTTP 5/5 and demo 1/1; risk items 1 and 2 (seeded accounts and caller-supplied request correlation)

## Log
- L1: Procede con los puntos 4, 5 y 6 en un worktree diferente, no integres hasta que te indique
- L2: Isolated branch from `11794eb`; pre-existing Notifications and JWT test edits in the main worktree are outside scope.
- L3: Observed RED for SMTP selection, public status, safe trace correlation, and opt-in demo login. The baseline also reproduced the known `RejectsMissingOrShortJwtSecretOnStartup` race; its separate fix was not copied into this branch.
- L4: Targeted SMTP, HTTP and demo checks passed. Demo-only variable substitution is disabled because DbUp otherwise interprets BCrypt's dollar delimiters as variable syntax. Existing schema scripts remain unchanged.
- L5: `docker compose config --quiet` failed on the baseline (no Compose file) and now passes. Release publish succeeded from the local package cache. With cached Compose PostgreSQL and Mailpit services, the published API ran locally in Docker mode: readiness 200, customer registration 201, one email in Mailpit, and 27 valid JSON lines with the expected request trace. The .NET SDK/runtime base images are not cached; the image was not built or started.
- L6: Final solution build passed with zero warnings/errors. Full suite: 101 passed of 102; the sole failure was the same baseline JWT startup-test `ObjectDisposedException`. No change to that test.
- L7: Independent verifier found no candidate-caused blockers. S1, S3, and S4 met; S2 remains partial. Compose independently requires both secrets and passes with disposable values. Full proof still requires building and starting the API image, checking readiness, and checking the runtime UID. No remote pulls or integration performed.
- L8: The user authorized anonymous pulls of the public .NET base images and public NuGet restore. `docker compose build api` succeeded; the first smoke's log parser failed on non-application output from Compose. A targeted rerun with `docker logs` on the same built image passed: readiness 200, non-root UID 1654, public status, demo login, customer registration 201, one SMTP message in Mailpit, and 30 valid JSON log entries matching the trace assertion. The temporary Compose project and volume were removed. No merge, push, or publication.
- L9: Realiza a merge a main
- L10: Resolved `Program.cs` imports and backlog conflicts over main `e97cc26`, preserving Composition, transfer notifications, and the stabilized JWT test. The combined SMTP test host failed dependency validation without `ICustomerLookup`; registering the actual Customers module in the fixture fixed it. Focused SMTP tests passed 3/3, solution build had zero warnings/errors, combined suite passed 116/116, and `docker compose config --quiet` passed. The container image smoke in L8 covers the feature branch, not a new build of the merge. Local main integration only; no push.
