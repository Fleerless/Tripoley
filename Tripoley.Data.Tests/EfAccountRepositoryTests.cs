using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace Tripoley.Data.Tests;

[Collection("Postgres")]
public sealed class EfAccountRepositoryTests(PostgresFixture fixture)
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
    public async Task TryWithdrawAllAsync_WithEnoughChips_DrainsEveryAccountAndReportsTheAmounts()
    {
        await using var db = fixture.NewContext();
        var alice = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);
        var bob = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);

        var result = await Repo(db).TryWithdrawAllAsync([alice.Id, bob.Id], minimum: 1);

        Assert.Equal(BuyInResult.Success, result.Status);
        Assert.Equal(Account.StartingChips, result.Amounts[alice.Id]);
        Assert.Equal(Account.StartingChips, result.Amounts[bob.Id]);
        Assert.Equal(0, (await Repo(db).GetAsync(alice.Id))!.ChipBalance);
        Assert.Equal(0, (await Repo(db).GetAsync(bob.Id))!.ChipBalance);
    }

    [Fact]
    public async Task TryWithdrawAllAsync_AtExactlyTheMinimum_Succeeds()
    {
        await using var db = fixture.NewContext();
        var alice = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);

        var result = await Repo(db).TryWithdrawAllAsync([alice.Id], minimum: Account.StartingChips);

        Assert.Equal(BuyInResult.Success, result.Status);
        Assert.Equal(Account.StartingChips, result.Amounts[alice.Id]);
    }

    [Fact]
    public async Task TryWithdrawAllAsync_WhenOneAccountIsBelowTheMinimum_RollsBackEveryDebit()
    {
        await using var db = fixture.NewContext();
        var alice = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);
        var broke = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);
        await Repo(db).TryWithdrawAllAsync([broke.Id], minimum: 1);

        var result = await Repo(db).TryWithdrawAllAsync([alice.Id, broke.Id], minimum: 1);

        Assert.Equal(BuyInResult.InsufficientFunds, result.Status);
        Assert.Empty(result.Amounts);
        Assert.Equal(Account.StartingChips, (await Repo(db).GetAsync(alice.Id))!.ChipBalance);
    }

    [Fact]
    public async Task TryWithdrawAllAsync_WithAnUnknownAccount_RollsBackAndReturnsUnknownAccount()
    {
        await using var db = fixture.NewContext();
        var alice = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);

        var result = await Repo(db).TryWithdrawAllAsync([alice.Id, Guid.NewGuid()], minimum: 1);

        Assert.Equal(BuyInResult.UnknownAccount, result.Status);
        Assert.Empty(result.Amounts);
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
    public async Task FindByExternalSubjectAsync_ReturnsTheMatchingAccount()
    {
        await using var db = fixture.NewContext();
        string subject = $"sub-{Guid.NewGuid()}";
        await Repo(db).CreateAsync(subject, $"u{Guid.NewGuid():N}"[..12], null);

        Assert.NotNull(await Repo(db).FindByExternalSubjectAsync(subject));
        Assert.Null(await Repo(db).FindByExternalSubjectAsync($"missing-{Guid.NewGuid()}"));
    }

    [Fact]
    public async Task DeleteAsync_RemovesTheAccountAndCascadesStats()
    {
        await using var db = fixture.NewContext();
        var account = await Repo(db).CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);

        Assert.True(await Repo(db).DeleteAsync(account.Id));

        Assert.Null(await Repo(db).GetAsync(account.Id));
        Assert.Empty(await db.AccountStats.Where(s => s.AccountId == account.Id).ToListAsync());
    }

    [Fact]
    public async Task DeleteAsync_WithAnUnknownAccount_ReturnsFalse()
    {
        await using var db = fixture.NewContext();

        Assert.False(await Repo(db).DeleteAsync(Guid.NewGuid()));
    }
}
