using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Banking.Shared.Infrastructure.Persistence;

public static class PostgresErrors
{
    /// <summary>True when the save broke the named unique constraint.</summary>
    public static bool IsUniqueViolation(this DbUpdateException exception, string constraintName) =>
        exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } postgres
        && string.Equals(postgres.ConstraintName, constraintName, StringComparison.OrdinalIgnoreCase);
}
