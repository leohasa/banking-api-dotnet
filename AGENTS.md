# Banking API (.NET) — rules for coding agents

Teaching project: modular monolith banking API in .NET 10, FastEndpoints, EF Core, Dapper, and PostgreSQL
(Docker Compose). Each module is organized as vertical slices (REPR), with hexagonal ports and adapters and the
Clean Architecture dependency rule applied pragmatically. An HTTP entry point (`Banking.Api`) is in place; a
Blazor Server entry point (`Banking.Web`) will reuse the same modules and compositions.

Pending work lives in `docs/next-steps.md`. Update that file whenever you finish an item listed there.

## Commands

```powershell
dotnet build Banking.slnx                     # warnings are errors
dotnet test --project tests/Banking.Tests     # needs Docker (Testcontainers); on this machine: kiri engine start
dotnet run --project src/Banking.Api          # http://127.0.0.1:8080; needs user-secrets (see README.md)
docker compose up --build                     # API + PostgreSQL 17 + Mailpit
```

## Architecture & Rules

1. **One slice per use case**, in `src/Modules/<Module>/Banking.<Module>/UseCases/<Case>/`:
   - `Http/<Case>Endpoint.cs`: a single file holding the FastEndpoints endpoint, nested `<Case>Request`,
     `<Case>Response` and `RequestValidator`, plus the Mapperly `<Case>WebMapper`. Never name nested records
     `Request` or `Response`: they hide FastEndpoints base members.
   - `Core/`: the command or query, the result, `<Case>UseCase`, and any output ports used only by that slice.
2. **Shared parts of a module:**
   - `Domain/`.
   - `Core/`: `Ports/Out` for ports shared across use cases, `Exceptions`, `ReadModel`, and `Events` for listeners.
   - `Infrastructure/`: one folder per responsibility (`Persistence`, `Email`, `Storage`, `Security`).
   - `Banking.<Module>.Contracts`: public events, lookup interfaces, summary DTOs, and cross-module exceptions.
3. **The domain is plain C#.** No EF Core, ASP.NET Core, FastEndpoints, or FluentValidation in `Domain/`.
4. **Use cases** expose `ExecuteAsync(command or query, CancellationToken)`. They return a result or read model
   and never touch HTTP requests, responses, EF records, `HttpContext`, `IResult`, `IFormFile`, or status codes.
5. **Pragmatic registration:** a use case is a concrete `internal sealed` class registered in `<Module>Module.cs`.
   It gets no interface, and there is no mediator.
6. **The domain is separate from persistence.**
   - `<Entity>Record` (EF Core) and `<Entity>PersistenceMapper` (Mapperly) live in `Infrastructure/Persistence`.
   - Persistence adapters implement the output ports and detach the record after `SaveChangesAsync`, so the next
     save maps a fresh record.
7. **Module boundaries and compositions.**
   - A slice never calls another slice.
   - Between modules, only `Banking.<Other>.Contracts` may be referenced: `Accounts` → `Customers.Contracts`;
     `Notifications` → `Customers.Contracts` and `Accounts.Contracts`. Nobody depends on `Notifications` or
     `Identity`.
   - Cross-module read queries live in `src/Banking.Composition` (`Banking.Composition`), outside `src/Modules/`,
     and depend only on module `Contracts` and `Banking.Shared.Infrastructure`. No module depends on
     `Banking.Composition`.
8. **Endpoints only translate HTTP:** route, roles/policies, status code, and headers.
   - Shape validation lives in a FluentValidation `Validator<TRequest>`, with one Spanish message per rule.
   - Business rules live in the use case or the domain.
9. **Centralized errors (Problem Details, RFC 9457):**
   - `Banking.Api/Errors/ProblemDetailsExceptionHandler` translates application exceptions and `DbUpdateException`.
   - `ValidationProblems` (and `Program.cs` validation handling) translates validation and binding failures.
   - JWT authentication events handle `401` and `403`.
   - Application exceptions inherit from `Banking.Shared.Errors` (`NotFoundException`, `ConflictException`,
     `BusinessRuleException`, `InvalidInputException`, `UnauthorizedException`) and know nothing about HTTP.
     Endpoints never catch exceptions.
   - Every Problem Details response carries `instance` and `traceId`.
10. **Preserve the HTTP contract:** keep routes, status codes, success JSON, Problem Details fields, and Spanish
    API messages stable unless a task explicitly asks to change them.
11. **Tactical DDD only where complexity justifies it:** applied in `Accounts` (`Money` value object and `Account`
    aggregate root, whose invariants live in the root with domain operations and no public setters). Do not
    introduce tactical DDD elsewhere unless a task asks for it.
    - No MediatR or AutoMapper.
    - No unrequested requirements or dependencies.
    - Package versions live only in `Directory.Packages.props`, pinned to the .NET 10 line.
12. **Interfaces carry the `I` prefix** (`ICustomerRepository`, `IEmailSender`, `ICustomerLookup`,
    `IAccountLookup`).
13. **Listings are paged.**
    - Query parameters: `page` (0-based), `size` (default and maximum cap), and `sort` (allowlisted fields only,
      ties broken by `id`).
    - Response: `{ "content": [...], "page": { size, number, totalElements, totalPages } }`.
14. **Schema changes only through a new DbUp script** `src/Banking.Api/Database/Scripts/NNNN_description.sql`.
    - Never edit a script that has already run.
    - Opt-in demo seed scripts live separately under `src/Banking.Api/Database/Demo/` (`DemoData:Enabled`).
    - EF Core only maps the schema: no EF migrations and no `EnsureCreated`.
15. **Transactions.** The write use case owns the boundary (`await using var tx = await
    unitOfWork.BeginTransactionAsync(ct)` on its module's `I<Module>UnitOfWork`, then `await tx.CommitAsync(ct)`).
    Adapters call `SaveChangesAsync` and never open transactions.
16. **Complex reads use Dapper** in query adapters under `Infrastructure/Persistence`, on the shared
    `NpgsqlDataSource`. Always pass parameters; never concatenate values into SQL.
17. **No credentials in Git.** Secrets (`ConnectionStrings__Banking`, `Jwt__Secret`) come from user-secrets or
    environment variables; `appsettings*.json` hold no secrets. Never log passwords, hashes, secrets, or raw
    tokens.
18. **Minimal visibility.**
    - Everything is `internal` except `<Module>Module` (`CompositionModule`) and `*.Contracts` projects.
    - Tests reach internals through `InternalsVisibleTo` (`Banking.Tests`, plus `DynamicProxyGenAssembly2` where
      NSubstitute mocks internal interfaces).
19. **No nested conditionals:** use guard clauses with early returns or exceptions.
20. **Each module owns its tables and its `ModuleDbContext`.**
    - A module never maps another module's tables.
    - Foreign aggregates are referenced by id (`long CustomerId`), with no navigation property and no cross-module
      foreign key.
21. **Events after commit.**
    - Use cases publish through `IEventPublisher` inside their transaction; event types live in the publisher's
      `Contracts`.
    - Listeners implement `IEventListener<TEvent>` in the subscriber's `Core/Events` and are registered in its
      module.
    - `AfterCommitEventsInterceptor` dispatches listeners only after commit and discards events on rollback or
      uncommitted disposal.
    - A listener writes through its own module's `DbContext`; failures are logged and never undo the original
      operation.
22. **Security.**
    - Stateless HS256 JWT authentication; `Jwt:Secret` must be non-whitespace and at least 32 UTF-8 bytes,
      validated at startup (`ValidateOnStart()`).
    - Authorization `FallbackPolicy` requires an authenticated user by default.
    - Every protected endpoint declares its roles (`Roles(...)`) and, where applicable, an ownership policy
      (`AuthorizationPolicies.TellerOrCustomerOwner`, `AuthorizationPolicies.TellerOrAccountOwner`, or
      `ResourceOwnership` checks).
    - `AllowAnonymous()` is used only on explicitly public routes (`POST /api/auth/login`, `GET /api/status`,
      `/health/live`, `/health/ready`, `/openapi`, `/scalar`).
    - Every protected route gets `401` and `403` tests.
23. **Email and observability.**
    - Notifications use `ConsoleEmailSender` in development/tests and `SmtpEmailSender` (MailKit, 2 s timeout) in
      Docker (`Mailpit`), masking recipient addresses in logs.
    - `RequestTraceMiddleware` accepts or generates safe `X-Trace-Id` headers and attaches `traceId` to logs and
      Problem Details. Docker uses compact JSON logs (`appsettings.Docker.json`).
24. **Build hygiene and language.**
    - `TreatWarningsAsErrors` is on, and Mapperly's unmapped-member diagnostics (`RMG012`, `RMG020`) are errors.
      Never suppress a warning to make the build pass.
    - Identifiers, comments, logs, commits, and docs are in English. API messages (validation, Problem Details,
      notification emails) are in Spanish.

## Tests

- **Test-first for behavior changes:** write a failing test first, verify it fails for the right reason, then
  implement the minimal code to pass.
- Unit tests of domain logic and use cases use NSubstitute doubles for ports. No host, no database.
- Integration tests go through `BankingApiFactory` (`TestWebApplicationFactory<Program>`), sharing one PostgreSQL
  container per session (`PostgresDatabase`, which applies DbUp scripts once).
  - Tests run in parallel on the shared database, so every test uses isolated data (`UniqueEmail.For(...)`, unique
    usernames).
  - Assert every observable effect: status code, body, `Location` / `X-Trace-Id` headers, Problem Details, and
    persisted rows via Dapper helpers.
- Tokens in tests come from `TestTokens` (`JsonWebTokenHandler`), not FastEndpoints `JwtBearer.CreateToken`
  (which requires a running FastEndpoints static service resolver).

## Checklist for adding a slice

1. Add a new DbUp script under `src/Banking.Api/Database/Scripts/` if the slice needs schema changes.
2. Implement `Core` (command or query, result, use case) and `Http` (endpoint, nested request/response,
   validator, Mapperly web mapper).
3. Add ports in `Core/Ports/Out`, adapters in `Infrastructure`, and DI registration in `<Module>Module.cs` (or
   `CompositionModule.cs`). Expose in `*.Contracts` only what other modules or compositions need.
4. Write unit tests and integration tests covering happy path, validation, business rules, `401`, and `403`.
5. Run `dotnet build Banking.slnx` and `dotnet test --project tests/Banking.Tests`.
6. Update `docs/next-steps.md` if the slice completes a tracked item.

## Way of working

- Do only the requested step. Mention anything left out at the end instead of doing it.
- When done:
  - Run the build and the tests.
  - List the files created, modified, and deleted.
  - Report any deviation from these rules.
- Commit only when asked. Use Conventional Commits, one slice per commit, with its tests and docs, and never add
  `Co-Authored-By` or AI attribution.
