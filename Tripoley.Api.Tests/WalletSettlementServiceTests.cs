using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Tripoley.Api.Rooms;
using Tripoley.Data;
using Tripoley.Engine;

namespace Tripoley.Api.Tests;

public class WalletSettlementServiceTests
{
    private sealed class CountingAccounts : IAccountRepository
    {
        public ConcurrentDictionary<Guid, int> Credits { get; } = new();
        public Func<Guid, int, Task>? OnCredit { get; set; }

        public Task CreditAsync(Guid id, int amount, CancellationToken cancellationToken = default)
        {
            OnCredit?.Invoke(id, amount);
            Credits.AddOrUpdate(id, amount, (_, running) => running + amount);
            return Task.CompletedTask;
        }

        public Task<Account?> FindByExternalSubjectAsync(string externalSubject, CancellationToken cancellationToken = default) =>
            Task.FromResult<Account?>(null);
        public Task<Account?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult<Account?>(null);
        public Task<Account> CreateAsync(string externalSubject, string username, string? email, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task<WithdrawAllResult> TryWithdrawAllAsync(IReadOnlyList<Guid> accountIds, int minimum, CancellationToken cancellationToken = default) =>
            Task.FromResult(new WithdrawAllResult(BuyInResult.Success, new Dictionary<Guid, int>()));
        public Task<bool> UpdateProfileAsync(Guid id, string username, string? avatarKey, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
        public Task UpdateEmailAsync(Guid id, string? email, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private static (WalletSettlementService service, CountingAccounts accounts) Build()
    {
        var accounts = new CountingAccounts();
        var provider = new ServiceCollection()
            .AddScoped<IAccountRepository>(_ => accounts)
            .BuildServiceProvider();
        var service = new WalletSettlementService(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<WalletSettlementService>.Instance);
        return (service, accounts);
    }

    private static Room RoomWithAccounts(out Guid alice, out Guid bob)
    {
        alice = Guid.NewGuid();
        bob = Guid.NewGuid();
        var room = new Room("ROOM01");
        room.AddMember("user-alice", "Alice", alice);
        room.AddMember("user-bob", "Bob", bob);
        return room;
    }

    [Fact]
    public async Task SettleAsync_CreditsEachAccountExactlyOnceUnderConcurrency()
    {
        var (service, accounts) = Build();
        var room = RoomWithAccounts(out var alice, out var bob);

        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => service.SettleAsync(room, force: true))));

        Assert.Equal(Game.StartingChips, accounts.Credits[alice]);
        Assert.Equal(Game.StartingChips, accounts.Credits[bob]);
    }

    [Fact]
    public async Task SettleAsync_WithNoAccountMembers_DoesNothing()
    {
        var (service, accounts) = Build();
        var room = new Room("ROOM02");
        room.AddMember("user-guest", "Guest");
        room.AddBot();

        await service.SettleAsync(room, force: true);

        Assert.Empty(accounts.Credits);
    }

    [Fact]
    public async Task SettleAsync_LogsAndContinuesWhenOneCreditFails()
    {
        var (service, accounts) = Build();
        var room = RoomWithAccounts(out var alice, out var bob);
        accounts.OnCredit = (id, _) =>
        {
            if (id == alice) throw new InvalidOperationException("db down");
            return Task.CompletedTask;
        };

        await service.SettleAsync(room, force: true);

        Assert.Equal(Game.StartingChips, accounts.Credits[bob]);
    }
}
