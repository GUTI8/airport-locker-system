using LockerSystem.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Testcontainers.PostgreSql;

namespace LockerSystem.Infrastructure.Tests.Persistence;

/// <summary>
/// Starts a throwaway PostgreSQL container, applies our migrations (and the 36-locker seed),
/// and deletes the container when the tests finish.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:17")   // same version as compose.yaml
        .Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();

        await using var context = CreateContext();
        await context.Database.MigrateAsync();   // runs InitialCreate, exactly like production
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();

    /// <summary>A fresh DbContext. Optionally counts queries and/or prints the SQL.</summary>
    public LockerSystemDbContext CreateContext(
        DbCommandInterceptor? interceptor = null, Action<string>? logSql = null)
    {
        var builder = new DbContextOptionsBuilder<LockerSystemDbContext>()
            .UseNpgsql(_container.GetConnectionString());

        if (interceptor is not null)
        {
            builder.AddInterceptors(interceptor);
        }

        if (logSql is not null)
        {
            builder.LogTo(logSql, [RelationalEventId.CommandExecuted]);
        }

        return new LockerSystemDbContext(builder.Options);
    }
}