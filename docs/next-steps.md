# Next steps

Working notes for resuming the .NET port. The architecture rules and the checklist for porting a slice are in
`AGENTS.md`; read it first.

## Where things stand (2026-12-18)

- Reference: the Java project `../banking-api-live-coding` at commit `900131a`
  (`src/main/java/gt/edu/cunoc/banking/...`). Port behavior, routes, status codes and Spanish API messages from there.
- Done:
  - The solution base: modules, central package versions, DbUp, Serilog, Problem Details, JWT validation,
    authorization `FallbackPolicy` (with explicit `AllowAnonymous()` on `/openapi`, `/scalar`, `/health/*`),
    `ResourceOwnership` + named ownership policies (`TellerOrCustomerOwner`, `TellerOrAccountOwner`), and the
    after-commit events.
  - `POST /api/customers` end to end (publishes `CustomerRegistered`; Notifications records a welcome notice).
  - `POST /api/auth/login` end to end (`Banking.Identity`: `app_users` DbUp script, `BCrypt.Net-Next` with dummy
    comparison for unknown users, `JsonWebTokenHandler` HS256 token issuance with `role` and `customer_id` claims).
  - Customers: `GET /api/customers/{id}`, `GET /api/customers`, `PUT /api/customers/{id}`, and
    `POST /api/customers/{id}/photo`. Reads use Dapper; photo uploads are limited to 2 MiB.
    Accounts uses the production `ICustomerLookup` implemented by Customers.
  - Accounts: `POST /api/accounts`, `GET /api/customers/{id}/accounts`,
    `GET /api/accounts/{id}/statement`, and `POST /api/transfers`. Transfers publish `TransferCompleted`.
    Customer and account ownership checks use the shared policies and the Accounts ownership lookup.
    `Banking.Accounts.Contracts` exposes `IAccountLookup` and `AccountSummary`.
  - Notifications: `IEventListener<TransferCompleted>` records a `TRANSFERENCIA` notice for the source holder via
    `ICustomerLookup` after commit; email failures are recorded as `FALLIDA` without rolling back the transfer.
  - Composition: `GET /api/customers/{id}/profile-with-accounts` (`Banking.Composition`, outside the modules,
    composing only `Banking.Customers.Contracts` and `Banking.Accounts.Contracts` with `TellerOrCustomerOwner`).
- Tests: 107 TUnit unit and integration tests on PostgreSQL through Testcontainers. Docker must be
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

Each slice follows the checklist in `AGENTS.md`. Java sources are relative to `src/main/java/gt/edu/cunoc/banking/`.

1. **SMTP email.** Java: `notifications/infrastructure/notification/SmtpEmailSender.java`.
   - Port it with MailKit, using 2 s timeouts.
   - Choose the adapter per environment: console in development and tests, SMTP in Docker (Mailpit).
2. **Docker.** Java: `Dockerfile`, `compose.yaml`.
   - Multi-stage image on `mcr.microsoft.com/dotnet/aspnet:10.0`, which is non-root by default.
   - Compose with `postgres:17` and `axllent/mailpit`.
   - JSON logs in the container (Serilog `CompactJsonFormatter` via `appsettings.Docker.json`).
3. **Parity details.**
   - `GET /api/status` (Java: `shared/StatusController.java`).
   - `X-Trace-Id` request/response header (Java: `shared/RequestTracingFilter.java`). Today the problem `traceId` is
     ASP.NET's W3C id.
   - Demo data as a separate DbUp script set enabled by configuration (`db/demo/R__datos_demostracion.sql`).
4. **Blazor Server entry point.** Do this after the API reaches parity.
   - Add a `Banking.Web` host that reuses the modules (a `Ui` folder per slice, or one Razor Class Library per module).
   - Register module UI assemblies in `Router.AdditionalAssemblies` and `MapRazorComponents<App>().AddAdditionalAssemblies(...)`.
   - In Blazor Server a scoped `DbContext` lives for the whole circuit. Revisit how `ModuleDbContext` and
     `AfterCommitEvents` are scoped, for example with `AddDbContextFactory` or a scope per operation.

## Open suggestions from the security review

- `Problems.WriteAsync` uses `IProblemDetailsService`. It writes nothing when the client accepts only `text/html`;
  the status is still correct. If that matters, write `application/problem+json` directly.
