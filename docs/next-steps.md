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
- Tests: 44 TUnit tests (unit tests, plus integration tests on PostgreSQL through Testcontainers). Docker must be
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

1. **Customers: get, list, edit, upload photo.** Java routes:
   - `GET /api/customers/{id}` (apply `AuthorizationPolicies.TellerOrCustomerOwner`)
   - `GET /api/customers` (paging, name filter, sort, max size)
   - `PUT /api/customers/{id}`
   - `POST /api/customers/{id}/photo` (multipart, 2 MB)

   Java: `customers/usecases/{get,list,edit,uploadphoto}`, `customers/core/readmodel`, `customers/infrastructure/storage/MockPhotoStorage`.
   - Use Dapper for the read model queries.
   - The photo endpoint needs `AllowFileUploads()` in FastEndpoints, and a size limit.
2. **Accounts module.** Java routes:
   - `POST /api/accounts`
   - `GET /api/customers/{id}/accounts` (apply `AuthorizationPolicies.TellerOrCustomerOwner`)
   - `GET /api/accounts/{id}/statement` (apply `AuthorizationPolicies.TellerOrAccountOwner`)
   - `POST /api/transfers` (CUSTOMER; check source account ownership via `ResourceOwnership.OwnsAccountAsync` in the endpoint)

   Java: `accounts/`; scripts V1 (accounts part), V2 (non-negative balance), V3 (movements), V4 (drop FK to customers).
   - Accounts needs `ICustomerLookup` from `Banking.Customers.Contracts` (Java `customers/core/moduleapi`).
   - Register an `IAccountOwnershipLookup` adapter in `AccountsModule` backed by `IAccountLookup` (replaces the fail-closed `NullAccountOwnershipLookup` default).
   - The transfer publishes `TransferCompleted`.
3. **Transfer notification.** Java: `notifications/core/event/NotificationListeners.java`.
   - Add `IEventListener<TransferCompleted>`: a notice of kind `TRANSFERENCIA` to the source holder, looked up through
     `ICustomerLookup`.
4. **Composition.** Java route: `GET /api/customers/{id}/profile-with-accounts` (apply `AuthorizationPolicies.TellerOrCustomerOwner`); Java: `composition/profilewithaccounts`.
   - The endpoint composes both modules' public contracts only.
5. **SMTP email.** Java: `notifications/infrastructure/notification/SmtpEmailSender.java`.
   - Port it with MailKit, using 2 s timeouts.
   - Choose the adapter per environment: console in development and tests, SMTP in Docker (Mailpit).
6. **Docker.** Java: `Dockerfile`, `compose.yaml`.
   - Multi-stage image on `mcr.microsoft.com/dotnet/aspnet:10.0`, which is non-root by default.
   - Compose with `postgres:17` and `axllent/mailpit`.
   - JSON logs in the container (Serilog `CompactJsonFormatter` via `appsettings.Docker.json`).
7. **Parity details.**
   - `GET /api/status` (Java: `shared/StatusController.java`).
   - `X-Trace-Id` request/response header (Java: `shared/RequestTracingFilter.java`). Today the problem `traceId` is
     ASP.NET's W3C id.
   - Demo data as a separate DbUp script set enabled by configuration (`db/demo/R__datos_demostracion.sql`).
8. **Blazor Server entry point.** Do this after the API reaches parity.
   - Add a `Banking.Web` host that reuses the modules (a `Ui` folder per slice, or one Razor Class Library per module).
   - Register module UI assemblies in `Router.AdditionalAssemblies` and `MapRazorComponents<App>().AddAdditionalAssemblies(...)`.
   - In Blazor Server a scoped `DbContext` lives for the whole circuit. Revisit how `ModuleDbContext` and
     `AfterCommitEvents` are scoped, for example with `AddDbContextFactory` or a scope per operation.

## Open suggestions from the security review

- `Problems.WriteAsync` uses `IProblemDetailsService`. It writes nothing when the client accepts only `text/html`;
  the status is still correct. If that matters, write `application/problem+json` directly.
