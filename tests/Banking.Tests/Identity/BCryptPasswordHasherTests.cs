using Banking.Identity.Infrastructure.Security;

namespace Banking.Tests.Identity;

public class BCryptPasswordHasherTests
{
    private readonly BCryptPasswordHasher hasher = new();

    [Test]
    public async Task MatchesValidHashIncludingJava2aFormat()
    {
        // Demo hash from Java reference R__datos_demostracion.sql for "Demo#2026".
        const string javaDemoHash = "$2a$10$lZvS5y84YJtzwQkXL3jt7OuPNG5l3tecajC92x6hUmTrc3Yugr/sS";

        await Assert.That(hasher.Matches("Demo#2026", javaDemoHash)).IsTrue();
        await Assert.That(hasher.Matches("wrong-password", javaDemoHash)).IsFalse();
    }

    [Test]
    public async Task RejectsNullHashForUnknownUser()
    {
        await Assert.That(hasher.Matches("Demo#2026", null)).IsFalse();
    }
}
