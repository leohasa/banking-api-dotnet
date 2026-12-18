# Next steps

Working notes for resuming the .NET port. Read this file and `README.md` first.

## Where things stand (2026-12-18)

- Reference: the Java project `../banking-api-live-coding` at commit `900131a`
  (`src/main/java/gt/edu/cunoc/banking/...`). Port behavior, routes, status codes and Spanish API messages from there.
- Done:
  - The solution base: modules, central package versions, DbUp, Serilog, Problem Details, JWT validation and the
    after-commit events.
  - One slice end to end: `POST /api/customers`. It publishes `CustomerRegistered`; Notifications records a
    welcome notice.
- Tests: 14 TUnit tests (unit tests, plus integration tests on PostgreSQL through Testcontainers). Docker must be
  running; on this machine Docker is Kiri (`kiri engine start`).

## Decisions already taken

| Topic | Decision |
|---|---|
| Endpoints | FastEndpoints, one class per use case under `UseCases/<Case>/Http`, request/response records nested in the endpoint |
| Validation | FluentValidation `Validator<TRequest>` for the HTTP shape; business rules stay in the use case |
| Persistence | One `ModuleDbContext` per module, same database; EF Core for writes, Dapper for complex reads (query adapters) |
| Schema | DbUp scripts in `src/Banking.Api/Database/Scripts`, numbered `NNNN_description.sql`; EF never migrates |
| Mapping | Mapperly; unmapped members are build errors (RMG012, RMG020) |
| Events | `IEventPublisher` inside a module transaction; `AfterCommitEventsInterceptor` (EF transaction interceptor) runs `IEventListener<T>` after commit and discards on rollback. Not a SaveChanges interceptor: `SavedChanges` fires before an explicit transaction commits |
| Tests | TUnit + NSubstitute; integration via `BankingApiFactory` (`TestWebApplicationFactory<Program>`), shared container per session, unique emails per test |
| Tokens in tests | `JsonWebTokenHandler` (`TestTokens`). FastEndpoints `JwtBearer.CreateToken` needs a running FastEndpoints app (static service resolver) |
| Packages | Pinned to the .NET 10 line; the newest NuGet versions of several packages target .NET 11 only |

## Pending work, in suggested order

Each slice follows the checklist at the end. Java sources are relative to `src/main/java/gt/edu/cunoc/banking/`.

1. **Identity / login.** Java route: `POST /api/auth/login`.
   - Java: `identity/` and `shared/security/`; table `V6__crear_usuarios.sql`; demo data `db/demo/R__datos_demostracion.sql`.
   - Needs a users table script, password hashing (BCrypt.Net-Next), and token issuance with `JsonWebTokenHandler` using
     `JwtSettings` (issuer, ttl, role claim `role`, plus `customer_id` for customers).
2. **Customers: get, list, edit, upload photo.** Java routes:
   - `GET /api/customers/{id}`
   - `GET /api/customers` (paging, name filter, sort, max size)
   - `PUT /api/customers/{id}`
   - `POST /api/customers/{id}/photo` (multipart, 2 MB)

   Java: `customers/usecases/{get,list,edit,uploadphoto}`, `customers/core/readmodel`, `customers/infrastructure/storage/MockPhotoStorage`.
   - Use Dapper for the read model queries.
   - The photo endpoint needs `AllowFileUploads()` in FastEndpoints, and a size limit.
3. **Resource ownership.** Java: `shared/security/ResourceOwnership.java` and the rules in `SecurityConfig.java`.
   - `GET /api/customers/{id}` and its sub-resources: TELLER, or the CUSTOMER whose `customer_id` claim matches.
   - `GET /api/accounts/{id}/statement`: TELLER, or the owner of the account.
   - `POST /api/transfers`: CUSTOMER; the source account owner is checked in the endpoint.
4. **Accounts module.** Java routes:
   - `POST /api/accounts`
   - `GET /api/customers/{id}/accounts`
   - `GET /api/accounts/{id}/statement`
   - `POST /api/transfers`

   Java: `accounts/`; scripts V1 (accounts part), V2 (non-negative balance), V3 (movements), V4 (drop FK to customers).
   - Accounts needs `ICustomerLookup` from `Banking.Customers.Contracts` (Java `customers/core/moduleapi`).
   - The transfer publishes `TransferCompleted`.
5. **Transfer notification.** Java: `notifications/core/event/NotificationListeners.java`.
   - Add `IEventListener<TransferCompleted>`: a notice of kind `TRANSFERENCIA` to the source holder, looked up through
     `ICustomerLookup`.
6. **Composition.** Java route: `GET /api/customers/{id}/profile-with-accounts`; Java: `composition/profilewithaccounts`.
   - The endpoint composes both modules' public contracts only.
7. **SMTP email.** Java: `notifications/infrastructure/notification/SmtpEmailSender.java`.
   - Port it with MailKit, using 2 s timeouts.
   - Choose the adapter per environment: console in development and tests, SMTP in Docker (Mailpit).
8. **Docker.** Java: `Dockerfile`, `compose.yaml`.
   - Multi-stage image on `mcr.microsoft.com/dotnet/aspnet:10.0`, which is non-root by default.
   - Compose with `postgres:17` and `axllent/mailpit`.
   - JSON logs in the container (Serilog `CompactJsonFormatter` via `appsettings.Docker.json`).
9. **Parity details.**
   - `GET /api/status` (Java: `shared/StatusController.java`).
   - `X-Trace-Id` request/response header (Java: `shared/RequestTracingFilter.java`). Today the problem `traceId` is
     ASP.NET's W3C id.
   - Demo data as a separate DbUp script set enabled by configuration.
10. **Blazor Server entry point.** Do this after the API reaches parity.
    - Add a `Banking.Web` host that reuses the modules (a `Ui` folder per slice, or one Razor Class Library per module).
    - Register module UI assemblies in `Router.AdditionalAssemblies` and `MapRazorComponents<App>().AddAdditionalAssemblies(...)`.
    - In Blazor Server a scoped `DbContext` lives for the whole circuit. Revisit how `ModuleDbContext` and
      `AfterCommitEvents` are scoped, for example with `AddDbContextFactory` or a scope per operation.

## Open suggestions from the security review

- Set an authorization `FallbackPolicy` that requires an authenticated user. Mark `/openapi`, `/scalar` and
  `/health/*` with `AllowAnonymous()`, so a future minimal-API route is not public by accident.
- `Problems.WriteAsync` uses `IProblemDetailsService`. It writes nothing when the client accepts only `text/html`;
  the status is still correct. If that matters, write `application/problem+json` directly.
- Add a test that a short or empty `Jwt:Secret` aborts startup (`ValidateOnStart`).

## Checklist for a new slice

1. Read the Java use case, endpoint, ports, adapter and its tests (unit and integration).
2. Add a DbUp script if the slice needs schema. Never edit a script that has already run.
3. In `src/Modules/<Module>/Banking.<Module>/UseCases/<Case>/`:
   - `Core`: command or query, result, and use case.
   - `Http`: endpoint, nested request/response, validator, and Mapperly web mapper.
4. Ports in `Core/Ports/Out`, adapters in `Infrastructure`, and registration in `<Module>Module.cs`. Use `internal` by
   default; put only what other modules need in `*.Contracts`.
5. Writes that publish events: `await using var tx = await unitOfWork.BeginTransactionAsync(ct)`, then save, then
   `events.Publish(...)`, then `await tx.CommitAsync(ct)`.
6. Tests in `tests/Banking.Tests/<Module>/`:
   - Port the Java cases, asserting status, body, Problem Details and the persisted rows (Dapper helpers in
     `PostgresDatabase`).
   - Add a 401/403 case for every protected route.
7. `dotnet build` (warnings are errors), then `dotnet test --project tests/Banking.Tests`.
8. One Conventional Commit per slice, with its tests and docs.
