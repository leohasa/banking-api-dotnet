# Customers port
Branch: `feat/customers` from `1652698`. Delivery: `ask-on-risk`, local only. Runner: TUnit.
Forecast: multiple review slices, likely over 400 authored changed lines.

## Specs
- S1: `GET /api/customers/{id}` and `GET /api/customers` (paging, name filter, sort, max size); Dapper reads per `docs/next-steps.md` item 2.
- S2: `PUT /api/customers/{id}` and `POST /api/customers/{id}/photo` (multipart, 2 MB), per item 2.
- S3: `GET /api/customers/{id}` and its applicable Customers sub-resources: TELLER, or the CUSTOMER whose `customer_id` claim matches. Port the authorization of each route from Java `900131a`.
- S4: Customers owns the `ICustomerLookup` seam requested in item 4; port the Java contract and register its implementation.

## Tasks
- T1 · S1, S3 · delegated, isolated worktree · GREEN (4/4)
- T2 · S2, S3 · delegated, isolated worktree · GREEN (5/5)
- T3 · S4 · delegated, isolated worktree · GREEN (1/1)

## Log
- L1: En @docs/next-steps.md estan los pendientes del proyecto, necesito que lances un subagente para completar la funcionalidad del modulo de Customers y otro para el modulo de Accounts, cada uno debe trabajar en un worktree diferente al principal y no debes integrarlo hasta que te lo indique
- L2: Sí, procede
- L3: Confirmed `feat/customers` at `1652698`. Java `900131a` allows TELLER or owner for detail; list, edit and photo are TELLER-only. The original full Engram mirror was not found; initial read-back pending until the mirror is seeded.
- L4: Seeded and read back the full Engram mirror. T1 RED: 4 expected failures (missing GET detail returned 404; missing GET list returned 405). GREEN: 4 passed using local cached packages and the existing PostgreSQL fixture.
- L5: T2 RED: 5 expected failures (missing PUT returned 405; missing POST photo returned 404). GREEN: 5 passed, including 2 MiB success and 413 for one byte over, stored effects, normalized edits, and TELLER-only write authorization.
- L6: T3 RED: the contract was absent at baseline; after adding the fixed contract the test failed because DI returned no implementation. GREEN: 1 passed. Expanded verification covers route-ID precedence and missing multipart file behavior.
- L7: Unsupported photo content type initially returned 415 without the reference detail; after endpoint-local media negotiation the assertion passed. Final results: build 0 warnings/0 errors; focused Customers tests 13/13; full suite 27/27; `git diff --check` passed.
- L8: Shared framework edge parity remains: `src/Banking.Api/Errors/ValidationProblems.cs` uses one Problem Details shape for parameter and body validation, unlike the Java reference. Global mapping for malformed or server-rejected multipart is outside scope in `src/Banking.Api/Errors/ProblemDetailsExceptionHandler.cs`; production-server cases were not exercised by the TestServer suite.
- L9: Verification logs `customers-*.log` and reports `customers-results/` are under `%LOCALAPPDATA%/Temp/opencode/`. No schema change needed; `photo_reference` already exists.
