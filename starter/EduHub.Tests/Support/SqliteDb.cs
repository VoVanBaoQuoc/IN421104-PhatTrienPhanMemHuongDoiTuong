using EduHub.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace EduHub.Tests.Support;

public sealed class SqliteDb : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    public EduHubDbContext Context { get; }

    private SqliteDb(SqliteConnection connection, EduHubDbContext context)
    {
        _connection = connection;
        Context = context;
    }

    public static async Task<SqliteDb> CreateAsync()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<EduHubDbContext>()
            .UseSqlite(connection)
            .Options;
        var ctx = new EduHubDbContext(options);
        await ctx.Database.EnsureCreatedAsync();
        return new SqliteDb(connection, ctx);
    }

    public async ValueTask DisposeAsync()
    {
        await Context.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
