using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using Testcontainers.PostgreSql;
using Tripoley.Data;

namespace Tripoley.Api.Tests;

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

public sealed class EfAccountRepositoryTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private EfAccountRepository Repo(TripoleyDbContext db) => new(db, new FakeTimeProvider());

    [Fact]
    public async Task CreateAsync_PersistsTheAccountWithStartingChips()
    {
        await using var db = fixture.NewContext();
        var account = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"user{Guid.NewGuid():N}"[..12], "a@example.com");

        var found = await Repo(db).GetAsync(account.Id);
        Assert.Equal(Account.StartingChips, found!.ChipBalance);
    }

    [Fact]
    public async Task TryBuyInAsync_WithEnoughChips_DebitsEveryAccount()
    {
        await using var db = fixture.NewContext();
        var alice = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);
        var bob = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);

        var result = await Repo(db).TryBuyInAsync([alice.Id, bob.Id], 100);

        Assert.Equal(BuyInResult.Success, result);
        Assert.Equal(Account.StartingChips - 100, (await Repo(db).GetAsync(alice.Id))!.ChipBalance);
        Assert.Equal(Account.StartingChips - 100, (await Repo(db).GetAsync(bob.Id))!.ChipBalance);
    }

    [Fact]
    public async Task TryBuyInAsync_WhenOneAccountCannotAfford_RollsBackEveryDebit()
    {
        await using var db = fixture.NewContext();
        var alice = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);
        var broke = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);
        await Repo(db).TryBuyInAsync([broke.Id], Account.StartingChips); // drain broke to 0

        var result = await Repo(db).TryBuyInAsync([alice.Id, broke.Id], 100);

        Assert.Equal(BuyInResult.InsufficientFunds, result);
        Assert.Equal(Account.StartingChips, (await Repo(db).GetAsync(alice.Id))!.ChipBalance);
    }

    [Fact]
    public async Task TryBuyInAsync_WithAnUnknownAccount_ReturnsUnknownAccount()
    {
        await using var db = fixture.NewContext();
        var alice = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);

        var result = await Repo(db).TryBuyInAsync([alice.Id, Guid.NewGuid()], 100);

        Assert.Equal(BuyInResult.UnknownAccount, result);
        Assert.Equal(Account.StartingChips, (await Repo(db).GetAsync(alice.Id))!.ChipBalance);
    }

    [Fact]
    public async Task CreditAsync_IncreasesTheBalance()
    {
        await using var db = fixture.NewContext();
        var account = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);

        await Repo(db).CreditAsync(account.Id, 250);

        Assert.Equal(Account.StartingChips + 250, (await Repo(db).GetAsync(account.Id))!.ChipBalance);
    }

    [Fact]
    public async Task CreateAsync_WithACaseInsensitivelyDuplicateUsername_Throws()
    {
        await using var db = fixture.NewContext();
        string name = $"dup{Guid.NewGuid():N}"[..12];
        await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", name, null);

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", name.ToUpperInvariant(), null));
    }

    [Fact]
    public async Task FindByGoogleSubjectAsync_ReturnsTheMatchingAccount()
    {
        await using var db = fixture.NewContext();
        string subject = $"sub-{Guid.NewGuid()}";
        await Repo(db).CreateAsync(subject, $"u{Guid.NewGuid():N}"[..12], null);

        Assert.NotNull(await Repo(db).FindByGoogleSubjectAsync(subject));
        Assert.Null(await Repo(db).FindByGoogleSubjectAsync($"missing-{Guid.NewGuid()}"));
    }
}
