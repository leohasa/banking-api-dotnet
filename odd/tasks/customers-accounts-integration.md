# Customers and Accounts integration
Branch: `integration/customers-accounts` from `627316c`. Delivery: local `main` only. Runner: TUnit.
Forecast: fewer than 400 authored integration lines, excluding the existing module payloads.

## Specs
- S1: «integra a main». Retain the existing Identity module, security policies and public health/documentation routes.
- S2: Integrate both modules with the real Customers lookup and the ownership policies already present on `main`.
- S3: Verify the combined host and suite before advancing `main`; no push.

## Tasks
- T1 · S1 · inline · merge candidate assembled in `ce89ac2` and `9bc9abd`
- T2 · S2 · inline · RED (403 for owned numeric route); GREEN (focused 1/1)
- T3 · S3 · inline with independent verification (risk items 1, 2, 4) · build and suite green; verifier pending

## Log
- L1: integra a main
- L2: Source tips `bf5676e` and `ece1cb4`; main baseline `627316c`. Native review disabled by existing global preference.
- L3: Combined test first reproduced HTTP 403 for an owned numeric route. Shared ownership and the Accounts lookup restored authorization. Focused test passed 1/1; `dotnet build Banking.slnx --no-restore` had zero warnings/errors; combined TUnit suite passed 92/92; `git diff --check` passed.
