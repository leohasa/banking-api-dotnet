# Next steps

Working notes for resuming the .NET port. The architecture rules and the checklist for porting a slice are in
`AGENTS.md`; read it first.

## Where things stand (2026-12-18)

- Reference: the Java project `../banking-api-live-coding` at commit `900131a`
  (`src/main/java/gt/edu/cunoc/banking/...`). Port behavior, routes, status codes and Spanish API messages from there.
- Done (full HTTP API parity with the Java reference):
  - Solution base: modules, central package versions, DbUp, Serilog, Problem Details, JWT validation,
    authorization `FallbackPolicy` (with explicit `AllowAnonymous()` on `/openapi`, `/scalar`, `/api/status`,
    `/health/*`), `ResourceOwnership` + named ownership policies (`TellerOrCustomerOwner`, `TellerOrAccountOwner`),
    and after-commit events.
  - Identity: `POST /api/auth/login` (`app_users` DbUp script, `BCrypt.Net-Next` with dummy comparison for unknown
    users, `JsonWebTokenHandler` HS256 token issuance with `role` and `customer_id` claims).
  - Customers: `POST /api/customers` (publishes `CustomerRegistered`), `GET /api/customers/{id}`,
    `GET /api/customers`, `PUT /api/customers/{id}`, and `POST /api/customers/{id}/photo` (multipart, 2 MiB limit).
    Reads use Dapper; exposes `ICustomerLookup` and `CustomerSummary` in `Banking.Customers.Contracts`.
  - Accounts: `POST /api/accounts`, `GET /api/customers/{id}/accounts`, `GET /api/accounts/{id}/statement`, and
    `POST /api/transfers` (publishes `TransferCompleted`). Customer and account ownership checks use the shared
    policies and the Accounts ownership lookup; exposes `IAccountLookup` and `AccountSummary` in
    `Banking.Accounts.Contracts`.
  - Notifications: `IEventListener<CustomerRegistered>` (`BIENVENIDA`) and `IEventListener<TransferCompleted>`
    (`TRANSFERENCIA`, holder email via `ICustomerLookup`) run after commit; email failures are recorded as `FALLIDA`
    without rolling back the original operation.
  - Composition: `GET /api/customers/{id}/profile-with-accounts` (`Banking.Composition`, outside the modules,
    composing only `Banking.Customers.Contracts` and `Banking.Accounts.Contracts` with `TellerOrCustomerOwner`).
  - Docker delivery: MailKit SMTP adapter (`SmtpEmailSender`, 2 s timeout) for Docker Mailpit, console adapter for
    dev/tests, non-root multistage `Dockerfile`, `compose.yaml` (`postgres:17`, `axllent/mailpit`), and Serilog
    compact JSON logs (`appsettings.Docker.json`). See `README.md` for local setup.
  - API parity: public `GET /api/status`, `X-Trace-Id` request/response correlation (`RequestTraceMiddleware`), and
    opt-in DbUp demo data (`Database/Demo/0001_seed_demo.sql` via `DemoData:Enabled`).
- Tests: 116 TUnit unit and integration tests passing on PostgreSQL through Testcontainers (verified on `main` at
  `6bf92be`, 0 build warnings). Docker must be running; on this machine Docker is Kiri (`kiri engine start`).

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

## Pending work

The HTTP API has reached parity with the Java reference (`900131a`). Remaining work:

1. **Blazor Server entry point (`Banking.Web`).**
   - Add a `Banking.Web` host that reuses the modules and `Banking.Composition` (a `Ui` folder per slice, or one
     Razor Class Library per module).
   - Register module UI assemblies in `Router.AdditionalAssemblies` and `MapRazorComponents<App>().AddAdditionalAssemblies(...)`.
   - In Blazor Server a scoped `DbContext` lives for the whole circuit. Revisit how `ModuleDbContext` and
     `AfterCommitEvents` are scoped, for example with `AddDbContextFactory` or a scope per operation.

## Open suggestions from the security review

- `Problems.WriteAsync` uses `IProblemDetailsService`. It writes nothing when the client accepts only `text/html`;
  the status is still correct. If that matters, write `application/problem+json` directly.
