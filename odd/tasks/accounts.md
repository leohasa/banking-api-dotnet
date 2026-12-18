# Accounts port
Branch: `feat/accounts` from `1652698`. Delivery: `ask-on-risk`, local only. Runner: TUnit.
Forecast: multiple review slices, likely over 400 authored changed lines.

## Specs
- S1: `POST /api/accounts` and `GET /api/customers/{id}/accounts`; Accounts schema parity from item 4 in `docs/next-steps.md`.
- S2: `GET /api/accounts/{id}/statement`: TELLER, or the owner of the account.
- S3: `POST /api/transfers`: CUSTOMER; the source account owner is checked in the endpoint. The transfer publishes `TransferCompleted`.
- S4: Accounts needs `ICustomerLookup` from `Banking.Customers.Contracts` (Java `customers/core/moduleapi`). Customers owns the production implementation; verify Accounts in isolation and leave joint verification pending.

## Tasks
- T1 · S1, S4 · isolated open/list/schema tests green (6); real provider proof pending
- T2 · S2, S4 · isolated statement tests green (6)
- T3 · S3, S4 · isolated transfer and event tests green (10)

## Log
- L1: En @docs/next-steps.md estan los pendientes del proyecto, necesito que lances un subagente para completar la funcionalidad del modulo de Customers y otro para el modulo de Accounts, cada uno debe trabajar en un worktree diferente al principal y no debes integrarlo hasta que te lo indique
- L2: Sí, procede
- L3: Confirmed `feat/accounts` at `1652698`. Java returns the customer account list as an ID-ordered bare array; preserve that contract. The first T1 run confirmed the open route is absent (404 instead of 201, 401 and 403).
- L4: T1 RED: 6 failures, including missing balance constraint and customer list. GREEN: all 6 passed with PostgreSQL and a test-only Customers lookup.
- L5: T2 RED: 5 failures because the statement route and movements table were absent. GREEN: 5 passed. Read policies authorize against the route before request binding, including for malformed dates from a non-owner.
- L6: T3 RED: 10 failures across transfer and event tests because the route was absent. GREEN: all 10 passed, including rollback, competing debits and after-commit visibility. Checking handler input-error parity before final verification.
- L7: Input parity RED: 9 failures for malformed JSON, unparseable parameters, non-positive IDs, and query values filling account-opening JSON. JSON `null` separately reproduced two 500 responses. All 12 input cases now pass.
- L8: Historical statement RED: Windows selected the next day's credit for May 1, 2006. PostgreSQL IANA conversion restores the Java daylight-saving boundary; the focused suite passed 34/34.
- L9: `dotnet build Banking.slnx` succeeded with 0 warnings and 0 errors. `dotnet test --project tests/Banking.Tests` passed 48/48. Restore used the local package cache. Joint production startup and open/list against the real Customers provider remain pending.
- L10: Scratch and test reports: `%LOCALAPPDATA%/Temp/opencode/accounts-*`. Reports cover each RED/GREEN run, including `accounts-focused` and `accounts-full`.

## Changed files

Modified: `Banking.slnx`, `src/Banking.Api/Banking.Api.csproj`, `src/Banking.Api/Program.cs`, `docs/next-steps.md`, `odd/tasks/accounts.md`. The feature document was supplied as an untracked file. No source files deleted.

New files (paths relative to the listed roots):

```text
src/Banking.Api/Database/Scripts/
  0010_account_schema.sql
  0011_account_movements.sql
src/Modules/Customers/Banking.Customers.Contracts/
  CustomerSummary.cs
  ICustomerLookup.cs
src/Modules/Accounts/Banking.Accounts.Contracts/
  Banking.Accounts.Contracts.csproj
  TransferCompleted.cs
src/Modules/Accounts/Banking.Accounts/
  AccountsModule.cs
  Banking.Accounts.csproj
  Core/Exceptions/AccountNotFoundException.cs
  Core/Exceptions/CustomerNotFoundException.cs
  Core/Ports/Out/IAccountQueries.cs
  Core/Ports/Out/IAccountRepository.cs
  Core/Ports/Out/IAccountsUnitOfWork.cs
  Core/ReadModel/AccountDetails.cs
  Domain/Account.cs
  Domain/AccountType.cs
  Domain/InsufficientFundsException.cs
  Domain/Money.cs
  Domain/Movement.cs
  Http/AccountReadAuthorization.cs
  Http/AccountRequestParameters.cs
  Http/AccountsCaller.cs
  Infrastructure/Persistence/AccountPersistenceAdapter.cs
  Infrastructure/Persistence/AccountPersistenceMapper.cs
  Infrastructure/Persistence/AccountQueryAdapter.cs
  Infrastructure/Persistence/AccountRecord.cs
  Infrastructure/Persistence/AccountsDbContext.cs
  Infrastructure/Persistence/MovementPersistenceAdapter.cs
  Infrastructure/Persistence/MovementPersistenceMapper.cs
  Infrastructure/Persistence/MovementRecord.cs
  UseCases/AccountStatement/Core/AccountStatementUseCase.cs
  UseCases/AccountStatement/Http/AccountStatementEndpoint.cs
  UseCases/ListAccountsByCustomer/Core/ListAccountsByCustomerUseCase.cs
  UseCases/ListAccountsByCustomer/Http/ListAccountsByCustomerEndpoint.cs
  UseCases/OpenAccount/Core/OpenAccountUseCase.cs
  UseCases/OpenAccount/Http/OpenAccountEndpoint.cs
  UseCases/Transfer/Core/TransferUseCase.cs
  UseCases/Transfer/Http/TransferEndpoint.cs
tests/Banking.Tests/Accounts/
  AccountInputProblemsTests.cs
  AccountOpeningTests.cs
  AccountStatementTests.cs
  AccountsApiFactory.cs
  AccountsTestData.cs
  TransferEventTests.cs
  TransferTests.cs
```
