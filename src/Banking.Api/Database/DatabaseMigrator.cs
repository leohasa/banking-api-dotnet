using DbUp;

namespace Banking.Api.Database;

/// <summary>Versioned SQL scripts (Database/Scripts, embedded), journaled in the schemaversions table.</summary>
internal static class DatabaseMigrator
{
    public static void Apply(string connectionString, bool enableDemo = false, ILogger? logger = null)
    {
        ApplySet(connectionString, "Scripts", logger);
        if (enableDemo)
        {
            ApplySet(connectionString, "Demo", logger);
        }
    }

    private static void ApplySet(string connectionString, string folder, ILogger? logger)
    {
        var prefix = $"{typeof(DatabaseMigrator).Namespace}.{folder}.";
        var upgrade = DeployChanges.To
            .PostgresqlDatabase(connectionString)
            .WithScriptsEmbeddedInAssembly(typeof(DatabaseMigrator).Assembly,
                name => name.StartsWith(prefix, StringComparison.Ordinal))
            .WithTransactionPerScript();
        if (logger is null)
        {
            upgrade.LogToConsole();
        }
        else
        {
            upgrade.LogTo(logger);
        }
        if (folder == "Demo")
        {
            // BCrypt's dollar delimiters must reach PostgreSQL without DbUp variable substitution.
            upgrade.WithVariablesDisabled();
        }

        var result = upgrade.Build().PerformUpgrade();

        if (!result.Successful)
        {
            throw new InvalidOperationException("Database migration failed", result.Error);
        }
    }
}
