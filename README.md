# Banking API (.NET 10)

.NET replica of `banking-api-live-coding` (Java/Spring). Modular monolith with vertical slices (REPR) and
hexagonal ports per module. HTTP entry point first; a Blazor Server entry point will reuse the same modules.

## Layout

```
src/
  Banking.Api/                     host: Program.cs, errors, JWT, DbUp scripts
  Banking.Shared/                  framework-free: errors, IEventPublisher, IEventListener, IUnitOfWork
  Banking.Shared.Infrastructure/   ModuleDbContext, after-commit event interceptor, NpgsqlDataSource
  Modules/Customers/
    Banking.Customers.Contracts/   public API of the module (events, later lookups)
    Banking.Customers/             Domain, Core (ports), UseCases/<case>/{Core,Http}, Infrastructure
  Modules/Notifications/           listens to CustomerRegistered after commit
tests/Banking.Tests/               TUnit + NSubstitute; integration tests on PostgreSQL (Testcontainers)
```

Modules only see each other's `*.Contracts` project; everything else is `internal`.

## Stack

FastEndpoints (+ FluentValidation), EF Core + Npgsql (Dapper for complex reads), DbUp, Serilog,
Mapperly, TUnit, NSubstitute, Testcontainers. Versions live in `Directory.Packages.props`.

## Events after commit

Use cases publish through `IEventPublisher` inside a transaction opened with their module's unit of work.
`AfterCommitEventsInterceptor` (an EF Core transaction interceptor) runs the `IEventListener<T>`s only after
the commit and discards the events on rollback, like `@TransactionalEventListener` in the Java reference.
A failing listener is logged and never undoes the committed operation.

## Run

Requires the .NET 10 SDK and PostgreSQL. Secrets stay out of Git (user-secrets or environment variables):

```powershell
dotnet user-secrets --project src/Banking.Api set "ConnectionStrings:Banking" "Host=localhost;Port=5432;Database=banking;Username=<user>;Password=<password>"
dotnet user-secrets --project src/Banking.Api set "Jwt:Secret" "<at least 32 bytes>"
dotnet run --project src/Banking.Api        # http://127.0.0.1:8080, API reference at /scalar
```

The DbUp scripts in `src/Banking.Api/Database/Scripts` run at startup.

## Test

Docker must be running (Testcontainers starts `postgres:17`).

```powershell
dotnet test --project tests/Banking.Tests
```

## Next steps

Architecture rules for contributors and agents: [AGENTS.md](AGENTS.md). Pending work and decisions taken:
[docs/next-steps.md](docs/next-steps.md).
