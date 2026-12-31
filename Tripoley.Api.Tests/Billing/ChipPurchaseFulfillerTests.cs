using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Tripoley.Api.Billing;
using Tripoley.Api.Hubs;
using Tripoley.Api.Rooms;
using Tripoley.Data;

namespace Tripoley.Api.Tests.Billing;

public sealed class ChipPurchaseFulfillerTests
{
    private readonly Guid _aliceAccount = Guid.NewGuid();
    private readonly IChipPurchaseRepository _purchases = Substitute.For<IChipPurchaseRepository>();
    private readonly IAccountRepository _accounts = Substitute.For<IAccountRepository>();
    private readonly InMemoryRoomRegistry _registry = new(TimeProvider.System, TimeSpan.Zero, TimeSpan.Zero);
    private readonly ChipPurchaseFulfiller _fulfiller;

    public ChipPurchaseFulfillerTests()
    {
        _purchases.TryRecordAsync(Arg.Any<ChipPurchase>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(true);
        var hub = Substitute.For<IHubContext<GameHub>>();
        hub.Clients.Returns(Substitute.For<IHubClients>());
        _fulfiller = new ChipPurchaseFulfiller(_purchases, _accounts, _registry, hub, NullLogger<ChipPurchaseFulfiller>.Instance);
    }

    private PaidPurchase Paid(string transactionId = "cs_1") =>
        new(_aliceAccount, ChipPacks.Find("chips_100")!, "stripe", transactionId, 99, "usd");

    private Room StartedRoomWithAlice()
    {
        Room room = _registry.Create();
        room.AddMember(_aliceAccount.ToString(), "Alice", _aliceAccount);
        room.AddMember("user-bob", "Bob", Guid.NewGuid());
        room.SetReady(_aliceAccount.ToString(), true);
        room.SetReady("user-bob", true);
        Assert.True(room.StartGame());
        return room;
    }

    [Fact]
    public async Task FulfillAsync_WhenTheAccountIsNotSeated_CreditsTheWallet()
    {
        await _fulfiller.FulfillAsync(Paid(), CancellationToken.None);

        await _purchases.Received(1).TryRecordAsync(
            Arg.Is<ChipPurchase>(p => p.Chips == 100 && p.AccountId == _aliceAccount), true, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FulfillAsync_WhenTheAccountIsSeatedInAGame_AddsChipsToTheSeatInsteadOfTheWallet()
    {
        Room room = StartedRoomWithAlice();
        int before = room.FindMember(_aliceAccount.ToString())!.Player.ChipCount;

        await _fulfiller.FulfillAsync(Paid(), CancellationToken.None);

        Assert.Equal(before + 100, room.FindMember(_aliceAccount.ToString())!.Player.ChipCount);
        await _purchases.Received(1).TryRecordAsync(Arg.Any<ChipPurchase>(), false, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FulfillAsync_ForAnAlreadyRecordedPurchase_ChangesNothing()
    {
        Room room = StartedRoomWithAlice();
        int before = room.FindMember(_aliceAccount.ToString())!.Player.ChipCount;
        _purchases.ExistsAsync("stripe", "cs_1", Arg.Any<CancellationToken>()).Returns(true);

        await _fulfiller.FulfillAsync(Paid(), CancellationToken.None);

        Assert.Equal(before, room.FindMember(_aliceAccount.ToString())!.Player.ChipCount);
        await _purchases.DidNotReceive().TryRecordAsync(Arg.Any<ChipPurchase>(), Arg.Any<bool>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FulfillAsync_RetriedAfterALedgerFailure_DoesNotDoubleCreditTheSeat()
    {
        Room room = StartedRoomWithAlice();
        int before = room.FindMember(_aliceAccount.ToString())!.Player.ChipCount;
        _purchases.TryRecordAsync(Arg.Any<ChipPurchase>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<bool>(new InvalidOperationException("db down")), Task.FromResult(true));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _fulfiller.FulfillAsync(Paid(), CancellationToken.None));
        await _fulfiller.FulfillAsync(Paid(), CancellationToken.None);

        Assert.Equal(before + 100, room.FindMember(_aliceAccount.ToString())!.Player.ChipCount);
    }

    [Fact]
    public async Task FulfillAsync_WhenTheLedgerInsertLosesTheRace_CreditsNeitherSeatNorWallet()
    {
        Room room = StartedRoomWithAlice();
        int before = room.FindMember(_aliceAccount.ToString())!.Player.ChipCount;
        _purchases.TryRecordAsync(Arg.Any<ChipPurchase>(), Arg.Any<bool>(), Arg.Any<CancellationToken>()).Returns(false);

        await _fulfiller.FulfillAsync(Paid(), CancellationToken.None);

        Assert.Equal(before, room.FindMember(_aliceAccount.ToString())!.Player.ChipCount);
        await _accounts.DidNotReceive().CreditAsync(Arg.Any<Guid>(), Arg.Any<int>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FulfillAsync_WhenTheSeatBecomesUnavailableAfterRecording_CreditsTheWalletInstead()
    {
        Room room = StartedRoomWithAlice();
        int before = room.FindMember(_aliceAccount.ToString())!.Player.ChipCount;
        _purchases.TryRecordAsync(Arg.Any<ChipPurchase>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                room.SettleWallets(force: true);
                return Task.FromResult(true);
            });

        await _fulfiller.FulfillAsync(Paid(), CancellationToken.None);

        Assert.Equal(before, room.FindMember(_aliceAccount.ToString())!.Player.ChipCount);
        await _accounts.Received(1).CreditAsync(_aliceAccount, 100, Arg.Any<CancellationToken>());
    }
}
