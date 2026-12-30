using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace Tripoley.Data.Tests;

[Collection("Postgres")]
public sealed class EfAccountStatsRepositoryTests(PostgresFixture fixture)
{
    private static string UniqueName() => $"u{Guid.NewGuid():N}"[..12];

    private async Task<Account> NewAccount(TripoleyDbContext db) =>
        await new EfAccountRepository(db, new FakeTimeProvider())
            .CreateAsync($"sub-{Guid.NewGuid()}", UniqueName(), "a@example.com");

    [Fact]
    public async Task NewAccount_StartsWithZeroedStatsAndNoAchievements()
    {
        await using var db = fixture.NewContext();
        var account = await NewAccount(db);

        var profile = await new EfAccountStatsRepository(db, new FakeTimeProvider()).GetProfileAsync(account.Id);

        Assert.NotNull(profile);
        Assert.Equal(0, profile.Stats.GamesPlayed);
        Assert.Equal(0, profile.Stats.PokerHandsPlayed);
        Assert.Empty(profile.Achievements);
    }

    [Fact]
    public async Task GetProfileAsync_ForAnUnknownAccount_ReturnsNull()
    {
        await using var db = fixture.NewContext();

        Assert.Null(await new EfAccountStatsRepository(db, new FakeTimeProvider()).GetProfileAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task ApplyAsync_AddsTheDeltaToTheCounters()
    {
        await using var db = fixture.NewContext();
        var account = await NewAccount(db);
        var repo = new EfAccountStatsRepository(db, new FakeTimeProvider());

        await repo.ApplyAsync(account.Id, new StatsDelta(GamesPlayed: 1), []);
        await repo.ApplyAsync(account.Id, new StatsDelta(PokerHandsPlayed: 1, PokerHandsWon: 1), []);
        await repo.ApplyAsync(account.Id, new StatsDelta(PokerHandsPlayed: 1, MichiganRoundsWon: 1), []);

        var stats = (await repo.GetProfileAsync(account.Id))!.Stats;
        Assert.Equal(1, stats.GamesPlayed);
        Assert.Equal(2, stats.PokerHandsPlayed);
        Assert.Equal(1, stats.PokerHandsWon);
        Assert.Equal(1, stats.MichiganRoundsWon);
    }

    [Fact]
    public async Task ApplyAsync_UnlockingTheSameAchievementTwice_KeepsTheFirstUnlock()
    {
        await using var db = fixture.NewContext();
        var account = await NewAccount(db);
        var clock = new FakeTimeProvider();
        var repo = new EfAccountStatsRepository(db, clock);

        await repo.ApplyAsync(account.Id, new StatsDelta(), [AchievementType.PokerPot25, AchievementType.PokerFullHouse]);
        var firstUnlock = clock.GetUtcNow();
        clock.Advance(TimeSpan.FromHours(1));
        await repo.ApplyAsync(account.Id, new StatsDelta(), [AchievementType.PokerPot25]);

        var achievements = (await repo.GetProfileAsync(account.Id))!.Achievements;
        Assert.Equal(2, achievements.Count);
        Assert.Equal(firstUnlock, achievements.Single(a => a.Type == AchievementType.PokerPot25).UnlockedAt);
    }

    [Fact]
    public async Task ApplyAsync_CreditsChipRewardsForNewlyUnlockedAchievements()
    {
        await using var db = fixture.NewContext();
        var account = await NewAccount(db);
        var repo = new EfAccountStatsRepository(db, new FakeTimeProvider());

        await repo.ApplyAsync(account.Id, new StatsDelta(),
            [AchievementType.PokerPot25, AchievementType.PokerFullHouse]);

        var expected = Account.StartingChips
            + AchievementRewards.For(AchievementType.PokerPot25)
            + AchievementRewards.For(AchievementType.PokerFullHouse);
        Assert.Equal(expected, (await new EfAccountRepository(db, new FakeTimeProvider()).GetAsync(account.Id))!.ChipBalance);
    }

    [Fact]
    public async Task ApplyAsync_CreditsOnlyNewlyUnlockedAchievementsNotRepeats()
    {
        await using var db = fixture.NewContext();
        var account = await NewAccount(db);
        var repo = new EfAccountStatsRepository(db, new FakeTimeProvider());

        await repo.ApplyAsync(account.Id, new StatsDelta(), [AchievementType.PokerPot25]);
        await repo.ApplyAsync(account.Id, new StatsDelta(),
            [AchievementType.PokerPot25, AchievementType.PokerFullHouse]);

        var expected = Account.StartingChips
            + AchievementRewards.For(AchievementType.PokerPot25)
            + AchievementRewards.For(AchievementType.PokerFullHouse);
        Assert.Equal(expected, (await new EfAccountRepository(db, new FakeTimeProvider()).GetAsync(account.Id))!.ChipBalance);
    }

    [Fact]
    public async Task UpdateProfileAsync_ChangesUsernameAndAvatar()
    {
        await using var db = fixture.NewContext();
        var account = await NewAccount(db);
        var accounts = new EfAccountRepository(db, new FakeTimeProvider());

        var updated = await accounts.UpdateProfileAsync(account.Id, "NewName", "neon-cat");

        var found = await accounts.GetAsync(account.Id);
        Assert.True(updated);
        Assert.Equal("NewName", found!.Username);
        Assert.Equal("neon-cat", found.AvatarKey);
    }

    [Fact]
    public async Task UpdateProfileAsync_ToACaseOnlyVariantOfTheOwnName_Succeeds()
    {
        await using var db = fixture.NewContext();
        var account = await NewAccount(db);
        var accounts = new EfAccountRepository(db, new FakeTimeProvider());
        string name = account.Username;

        var updated = await accounts.UpdateProfileAsync(account.Id, name.ToUpperInvariant(), null);

        Assert.True(updated);
        Assert.Equal(name.ToUpperInvariant(), (await accounts.GetAsync(account.Id))!.Username);
    }

    [Fact]
    public async Task UpdateProfileAsync_ToANameAnotherAccountOwnsIgnoringCase_Throws()
    {
        await using var db = fixture.NewContext();
        var owner = await NewAccount(db);
        var other = await NewAccount(db);
        await using var freshDb = fixture.NewContext();

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            new EfAccountRepository(freshDb, new FakeTimeProvider())
                .UpdateProfileAsync(other.Id, owner.Username.ToUpperInvariant(), null));
    }

    [Fact]
    public async Task UpdateProfileAsync_ForAnUnknownAccount_ReturnsFalse()
    {
        await using var db = fixture.NewContext();

        Assert.False(await new EfAccountRepository(db, new FakeTimeProvider())
            .UpdateProfileAsync(Guid.NewGuid(), UniqueName(), null));
    }

    [Fact]
    public async Task UpdateEmailAsync_StoresTheNewEmail()
    {
        await using var db = fixture.NewContext();
        var account = await NewAccount(db);
        var accounts = new EfAccountRepository(db, new FakeTimeProvider());

        await accounts.UpdateEmailAsync(account.Id, "new@example.com");

        Assert.Equal("new@example.com", (await accounts.GetAsync(account.Id))!.Email);
    }
}
