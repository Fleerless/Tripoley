using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace Tripoley.Data.Tests;

public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var db = NewContext();
        await db.Database.MigrateAsync();
    }

    public TripoleyDbContext NewContext() =>
        new(new DbContextOptionsBuilder<TripoleyDbContext>()
            .UseNpgsql(_container.GetConnectionString())
            .Options);

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

[CollectionDefinition("Postgres")]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>;
