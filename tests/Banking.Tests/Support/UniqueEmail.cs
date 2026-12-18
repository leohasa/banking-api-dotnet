namespace Banking.Tests.Support;

/// <summary>Tests share one database and run in parallel: every test uses its own addresses.</summary>
internal static class UniqueEmail
{
    public static string For(string name) => $"{name}.{Guid.NewGuid():N}@example.test";
}
