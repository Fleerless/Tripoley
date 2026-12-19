using Microsoft.Extensions.Time.Testing;
using Tripoley.Data;

namespace Tripoley.Api.Tests;

public sealed class EfChipPurchaseRepositoryTests(PostgresFixture fixture) : IClassFixture<PostgresFixture>
{
    private static async Task<Account> NewAccount(TripoleyDbContext db) =>
        await new EfAccountRepository(db, new FakeTimeProvider())
            .CreateAsync($"sub-{Guid.NewGuid()}", $"u{Guid.NewGuid():N}"[..12], null);

    private static ChipPurchase Purchase(Guid accountId, string transactionId) => new()
    {
        AccountId = accountId,
        Provider = "stripe",
        ProviderTransactionId = transactionId,
        Sku = "chips_100",
        Chips = 100,
        AmountCents = 99,
        Currency = "usd",
    };

    [Fact]
    public async Task TryRecordAsync_WithCreditWallet_RecordsThePurchaseAndAddsTheChips()
    {
        await using var db = fixture.NewContext();
        var account = await NewAccount(db);
        var repo = new EfChipPurchaseRepository(db, new FakeTimeProvider());

        bool recorded = await repo.TryRecordAsync(Purchase(account.Id, "cs_credit"), creditWallet: true);

        Assert.True(recorded);
        Assert.True(await repo.ExistsAsync("stripe", "cs_credit"));
        var balance = (await new EfAccountRepository(db, new FakeTimeProvider()).GetAsync(account.Id))!.ChipBalance;
        Assert.Equal(Account.StartingChips + 100, balance);
    }

    [Fact]
    public async Task TryRecordAsync_WithoutCreditWallet_RecordsThePurchaseAndLeavesTheBalanceAlone()
    {
        await using var db = fixture.NewContext();
        var account = await NewAccount(db);
        var repo = new EfChipPurchaseRepository(db, new FakeTimeProvider());

        bool recorded = await repo.TryRecordAsync(Purchase(account.Id, "cs_seat"), creditWallet: false);

        Assert.True(recorded);
        var balance = (await new EfAccountRepository(db, new FakeTimeProvider()).GetAsync(account.Id))!.ChipBalance;
        Assert.Equal(Account.StartingChips, balance);
    }

    [Fact]
    public async Task TryRecordAsync_ForTheSameTransactionTwice_RecordsAndCreditsOnlyOnce()
    {
        await using var db = fixture.NewContext();
        var account = await NewAccount(db);
        var repo = new EfChipPurchaseRepository(db, new FakeTimeProvider());

        Assert.True(await repo.TryRecordAsync(Purchase(account.Id, "cs_dup"), creditWallet: true));
        Assert.False(await repo.TryRecordAsync(Purchase(account.Id, "cs_dup"), creditWallet: true));

        var balance = (await new EfAccountRepository(db, new FakeTimeProvider()).GetAsync(account.Id))!.ChipBalance;
        Assert.Equal(Account.StartingChips + 100, balance);
    }

    [Fact]
    public async Task ExistsAsync_ForAnUnknownTransaction_ReturnsFalse()
    {
        await using var db = fixture.NewContext();

        Assert.False(await new EfChipPurchaseRepository(db, new FakeTimeProvider()).ExistsAsync("stripe", "cs_never"));
    }
}
