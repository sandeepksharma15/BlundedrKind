using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BlunderKind.Persistence.Tests;

public sealed class SqliteSmokeTests
{
    [Fact]
    public async Task Sqlite_InMemoryDatabase_ExecutesQuery()
    {
        DbContextOptions options = new DbContextOptionsBuilder()
            .UseSqlite("Data Source=:memory:")
            .Options;
        await using DbContext context = new(options);

        int result = await context.Database.SqlQuery<int>($"SELECT 1 AS Value")
            .SingleAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, result);
    }
}
