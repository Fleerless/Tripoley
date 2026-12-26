using Tripoley.Api.Rooms;
using Tripoley.Engine;

namespace Tripoley.Api.Tests;

public class RoomWalletTests
{
    private static Room ReadyRoomWithTwoAccounts(out Guid alice, out Guid bob)
    {
        alice = Guid.NewGuid();
        bob = Guid.NewGuid();
        var room = new Room("ROOM01");
        room.AddMember("user-alice", "Alice", alice);
        room.AddMember("user-bob", "Bob", bob);
        room.SetReady("user-alice", true);
        room.SetReady("user-bob", true);
        return room;
    }

    [Fact]
    public void TryBeginStart_GrantsTheStartToASingleCaller()
    {
        var room = ReadyRoomWithTwoAccounts(out _, out _);

        Assert.True(room.TryBeginStart());
        Assert.False(room.TryBeginStart());
    }

    [Fact]
    public void TryBeginStart_FailsWhenNotEveryoneIsReady()
    {
        var room = ReadyRoomWithTwoAccounts(out _, out _);
        room.SetReady("user-bob", false);

        Assert.False(room.TryBeginStart());
    }

    [Fact]
    public void AbortStart_ReleasesTheGateForAnotherAttempt()
    {
        var room = ReadyRoomWithTwoAccounts(out _, out _);

        Assert.True(room.TryBeginStart());
        room.AbortStart();
        Assert.True(room.TryBeginStart());
    }

    [Fact]
    public void WalletAccountIds_ReturnsAccountMembersOnly()
    {
        var room = ReadyRoomWithTwoAccounts(out var alice, out var bob);
        room.AddMember("user-guest", "Guest");
        room.AddBot();

        var ids = room.WalletAccountIds();

        Assert.Equal(new HashSet<Guid> { alice, bob }, ids.ToHashSet());
    }

    [Fact]
    public void SettleWallets_WithoutForce_YieldsNothingUntilTheGameIsComplete()
    {
        var room = ReadyRoomWithTwoAccounts(out _, out _);

        Assert.Empty(room.SettleWallets());
    }

    [Fact]
    public void Leave_WhenAnAccountQuitsAGameWithNoOtherHumans_RefundsTheirRemainingChips()
    {
        var account = Guid.NewGuid();
        var room = new Room("ROOM07", new Random(1));
        room.AddMember("user-alice", "Alice", account);
        room.SetReady("user-alice", true);
        room.AddBot();
        Assert.True(room.StartGame());

        int chipsAtLeave = room.ReadGame((_, members) =>
            members.First(member => member.UserId == "user-alice").Player.ChipCount);
        room.Leave("user-alice");

        var refund = Assert.Single(room.TakePendingLeaverRefunds());
        Assert.Equal(account, refund.AccountId);
        Assert.Equal(chipsAtLeave, refund.Chips);
        Assert.Empty(room.TakePendingLeaverRefunds());
    }

    [Fact]
    public void Leave_WhenOtherHumansRemain_ForfeitsRatherThanRefunds()
    {
        var alice = Guid.NewGuid();
        var room = new Room("ROOM08", new Random(1));
        room.AddMember("user-alice", "Alice", alice);
        room.AddMember("user-bob", "Bob", Guid.NewGuid());
        room.SetReady("user-alice", true);
        room.SetReady("user-bob", true);
        Assert.True(room.StartGame());

        room.Leave("user-alice");

        Assert.Empty(room.TakePendingLeaverRefunds());
    }

    [Fact]
    public void SettleWallets_Forced_SnapshotsAccountChipsOnceAndSkipsGuestsAndBots()
    {
        var room = ReadyRoomWithTwoAccounts(out var alice, out var bob);
        room.AddMember("user-guest", "Guest");
        room.AddBot();

        var settlements = room.SettleWallets(force: true);

        Assert.Equal(new HashSet<Guid> { alice, bob }, settlements.Select(s => s.AccountId).ToHashSet());
        Assert.All(settlements, s => Assert.Equal(Game.StartingChips, s.Chips));
        Assert.Empty(room.SettleWallets(force: true));
    }
}
