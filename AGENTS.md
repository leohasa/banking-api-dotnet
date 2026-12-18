# Banking API (.NET) — rules for coding agents

This is a .NET 10 port of the Java/Spring teaching project `../banking-api-live-coding` (reference commit
`900131a`). It is a modular monolith on PostgreSQL. Each module is a set of vertical slices (REPR), with hexagonal
ports and the Clean Architecture dependency rule, applied pragmatically. An HTTP entry point comes first; a Blazor
Server entry point will later reuse the same modules.

Pending work lives in `docs/next-steps.md`. Update that file whenever you finish an item listed there.

## Commands

```powershell
dotnet build Banking.slnx                     # warnings are errors
dotnet test --project tests/Banking.Tests     # needs Docker (Testcontainers); on this machine: kiri engine start
dotnet run --project src/Banking.Api          # http://127.0.0.1:8080; needs user-secrets (see README)
```

## Rules

1. **One slice per use case**, in `src/Modules/<Module>/Banking.<Module>/UseCases/<Case>/`:
   - `Http/<Case>Endpoint.cs`: a single file. It holds the FastEndpoints endpoint and the nested `<Case>Request`,
     `<Case>Response` and `RequestValidator`, plus the Mapperly `<Case>WebMapper` declared in the same file. Do not
     name the nested records `Request` or `Response`: they would hide FastEndpoints base members.
   - `Core/`: the command or query, the result, `<Case>UseCase`, and the output ports that only this use case uses.
2. **Shared parts of a module:**
   - `Domain/`.
   - `Core/`: `Ports/Out` for ports used by several use cases, `Exceptions`, `ReadModel`, and `Events` for listeners.
   - `Infrastructure/`: one folder per responsibility (`Persistence`, `Email`, `Storage`).
   - What other modules may use goes in `Banking.<Module>.Contracts`: events, lookup interfaces, their DTOs, and the
     exceptions other modules handle.
3. **The domain is plain C#.** No EF Core, ASP.NET Core, FastEndpoints or FluentValidation.
4. **Use cases** expose `ExecuteAsync(command or query, CancellationToken)`. They return a result or a read model,
   and never touch requests, responses, EF records, `HttpContext`, `IResult`, `IFormFile` or status codes.
5. **Pragmatic choice:** a use case is a concrete `internal sealed` class registered in `<Module>Module.cs`. It gets
   no interface, and there is no mediator.
6. **The domain is separate from persistence.**
   - `<Entity>Record` (EF Core) and `<Entity>PersistenceMapper` (Mapperly) live in `Infrastructure/Persistence`.
   - The adapter implements the output ports.
   - The adapter detaches the record after `SaveChangesAsync`, so the next save maps a fresh record.
7. **Module boundaries.**
   - A slice never calls another slice.
   - Between modules, only `Banking.<Other>.Contracts` may be referenced: Accounts → Customers.Contracts;
     Notifications → Customers.Contracts and Accounts.Contracts. Nobody depends on Notifications.
   - A query that joins several modules is a composition. It lives outside the modules, uses only their Contracts,
     and no module depends on it.
8. **Endpoints only translate HTTP:** route, roles, status code and headers.
   - Shape validation is a FluentValidation `Validator<TRequest>`, with one Spanish message per rule.
   - Business rules live in the use case or the domain.
9. **Errors** are translated in one place:
   - `Banking.Api/Errors/ProblemDetailsExceptionHandler` handles exceptions.
   - `ValidationProblems` handles FastEndpoints validation failures.
   - The JWT events handle 401 and 403.

   All of them return Problem Details (RFC 9457). Application exceptions inherit from `Banking.Shared.Errors`
   (`NotFoundException`, `ConflictException`, `BusinessRuleException`, `InvalidInputException`,
   `UnauthorizedException`) and know nothing about HTTP. Endpoints do not catch exceptions.
10. **Keep the Java contract:** routes, status codes, success JSON, Problem Details fields and the Spanish messages
    stay as in the reference, unless the task asks to change them.
11. **Tactical DDD only where a task asks for it** (planned: the `Money` value object and the `Account` aggregate,
    whose invariants live in the root, which exposes operations and no setters).
    - No MediatR or AutoMapper.
    - No new requirements and no new dependencies unless the task asks for them.
    - Package versions live only in `Directory.Packages.props`, on the .NET 10 line.
12. **Interfaces carry the `I` prefix** (`ICustomerRepository`, `IEmailSender`, `ICustomerLookup`).
13. **Listings are paged.**
    - Query parameters: `page` (from 0), `size` (with a default and a maximum), and `sort` (allowed fields only,
      ties broken by `id`).
    - Response: `{ "content": [...], "page": { size, number, totalElements, totalPages } }`.
14. **Schema changes only through a new DbUp script** `src/Banking.Api/Database/Scripts/NNNN_description.sql`.
    - Never edit a script that has already run.
    - EF Core only maps the schema: no EF migrations and no `EnsureCreated`.
15. **Transactions.** The boundary is the use case that writes. It calls `await using var tx = await
    unitOfWork.BeginTransactionAsync(ct)` (its module's `I<Module>UnitOfWork`) and finally `await tx.CommitAsync(ct)`.
    Adapters call `SaveChangesAsync` but never open transactions.
16. **Complex reads use Dapper** in a query adapter under `Infrastructure/Persistence`, on the shared
    `NpgsqlDataSource`. Always pass parameters; never concatenate values into SQL.
17. **No credentials in Git.** They come from user-secrets or environment variables (`ConnectionStrings__Banking`,
    `Jwt__Secret`). `appsettings*.json` hold no secrets.
18. **Minimal visibility.**
    - Everything is `internal` except `<Module>Module` (registration) and the Contracts project.
    - Tests reach internals through `InternalsVisibleTo` (`Banking.Tests`, plus `DynamicProxyGenAssembly2` where
      NSubstitute mocks internal interfaces).
19. **No nested conditionals:** use guard clauses with early returns or exceptions.
20. **Each module owns its tables and its `ModuleDbContext`.**
    - A module never maps another module's tables.
    - Another aggregate is referenced by id (`long CustomerId`), with no navigation property and no cross-module
      foreign key.
21. **Events after commit.**
    - Use cases publish through `IEventPublisher`, inside their transaction. The event types live in the publisher's
      Contracts.
    - Listeners implement `IEventListener<TEvent>` in the subscriber's `Core/Events` and are registered in its
      module.
    - `AfterCommitEventsInterceptor` runs listeners only after the commit, and discards the events on rollback or
      when the transaction is disposed without a commit.
    - A listener writes through its own module's DbContext. Its failure is logged and never undoes the original
      operation.
22. **Security.**
    - Every endpoint declares its roles (`Roles("TELLER")`, ...). FastEndpoints denies by default.
    - `AllowAnonymous()` only on routes the Java reference leaves public.
    - Every protected route gets a 401 and a 403 test.
23. **Build hygiene.**
    - `TreatWarningsAsErrors` is on, and Mapperly's unmapped-member diagnostics (RMG012, RMG020) are errors.
    - Do not suppress a warning to make the build pass.
24. **Language.** Identifiers, comments, logs and docs in English. API messages (validation, Problem Details) stay
    in Spanish, as in the reference.

## Tests

- Unit tests of use cases use NSubstitute doubles for the ports. No host, no database.
- Integration tests:
  - They go through `BankingApiFactory` (`TestWebApplicationFactory<Program>`), with one PostgreSQL container per
    session (`PostgresDatabase`, which applies the DbUp scripts once).
  - Tests run in parallel on that shared database, so every test uses its own data (`UniqueEmail.For(...)`).
  - Assert every observable effect: status, body, `Location`, Problem Details, and the persisted rows (through the
    Dapper helpers in `PostgresDatabase`).
- Tokens come from `TestTokens` (`JsonWebTokenHandler`), not from FastEndpoints `JwtBearer.CreateToken`, which
  needs a running FastEndpoints app.
- For a behavior change: write the failing test first, then the code.

## Checklist for porting a slice

1. Read the Java use case, endpoint, ports and adapter, and their unit and integration tests, at the reference
   commit.
2. Add a DbUp script if the slice needs schema.
3. Write `Core` (command or query, result, use case) and `Http` (endpoint, nested request and response, validator,
   web mapper).
4. Add ports in `Core/Ports/Out`, adapters in `Infrastructure`, and the registration in `<Module>Module.cs`. Put in
   Contracts only what other modules need.
5. Port the Java test cases and add the 401 and 403 cases.
6. `dotnet build`, then `dotnet test --project tests/Banking.Tests`.
7. Update `docs/next-steps.md`.

## Way of working

- Do only the requested step. Mention anything left out at the end instead of doing it.
- When done:
  - Run the build and the tests.
  - List the files created, modified and deleted.
  - Report any deviation from these rules.
- Commit only when asked. Use Conventional Commits, one slice per commit, with its tests and docs.
