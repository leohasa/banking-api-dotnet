using DbUp;

namespace Banking.Api.Database;

/// <summary>Versioned SQL scripts (Database/Scripts, embedded), journaled in the schemaversions table.</summary>
internal static class DatabaseMigrator
{
    public static void Apply(string connectionString)
    {
        var result = DeployChanges.To
            .PostgresqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(DatabaseMigrator).Assembly)
            .WithTransactionPerScript()
            .LogToConsole()
            .Build()
            .PerformUpgrade();

        if (!result.Successful)
        {
            throw new InvalidOperationException("Database migration failed", result.Error);
        }
    }
}
