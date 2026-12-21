using Tripoley.Api.Rooms;
using Tripoley.Api.Stats;
using Tripoley.Engine;

namespace Tripoley.Api.Tests;

public class RoomOutcomeTests
{
    private readonly List<AccountEvent> _events = [];

    private Room StartedRoom(Guid alice, Guid bob)
    {
        Room room = new("ROOM01", new Random(1), dealAnimationDuration: TimeSpan.Zero, heartsRevealDuration: TimeSpan.Zero);
        room.OutcomesProduced += batch => _events.AddRange(batch);
        room.AddMember("user-alice", "Alice", alice);
        room.AddMember("user-bob", "Bob", bob);
        room.AddMember("user-guest", "Guest");
        room.AddBot();
        foreach (RoomMember member in room.Members()) room.SetReady(member.UserId, true);
        room.StartGame();
        return room;
    }

    [Fact]
    public void StartGame_PublishesGameStartedForAccountMembersOnly()
    {
        Guid alice = Guid.NewGuid(), bob = Guid.NewGuid();

        StartedRoom(alice, bob);

        Assert.Equal(
            new HashSet<Guid> { alice, bob },
            _events.OfType<GameStarted>().Select(started => started.AccountId).ToHashSet());
        Assert.Equal(2, _events.Count);
    }

    [Fact]
    public void Hearts_PublishesAPayoutPerAccountSeatThatHoldsPayCards()
    {
        Guid alice = Guid.NewGuid(), bob = Guid.NewGuid();
        Room room = StartedRoom(alice, bob);
        _events.Clear();

        PokerTestDriver.DriveThroughDealTransition(room);

        var accountSeats = room.Members().Where(member => member.AccountId is not null).Select(member => member.Player.Id).ToHashSet();
        int expected = room.Game!.CurrentHeartsAwards!
            .Select(award => award.SeatIndex)
            .Distinct()
            .Count(seat => accountSeats.Contains(room.Game.CurrentDeal!.Seats[seat].Player.Id));
        Assert.Equal(expected, _events.OfType<HeartsPayout>().Count());
    }

    [Fact]
    public void PokerShowdown_PublishesAHandPerAccountSeatWithTheWinnerFlagged()
    {
        Guid alice = Guid.NewGuid(), bob = Guid.NewGuid();
        Room room = StartedRoom(alice, bob);
        _events.Clear();

        PokerTestDriver.DriveToShowdownGate(room);

        var hands = _events.OfType<PokerHandPlayed>().ToList();
        Assert.Equal(new HashSet<Guid> { alice, bob }, hands.Select(hand => hand.AccountId).ToHashSet());

        Game game = room.Game!;
        var accountPlayerIds = room.Members().Where(member => member.AccountId is not null).Select(member => member.Player.Id).ToHashSet();
        int accountWinners = game.CurrentPokerAwards!.Count(award =>
            award.Chips > 0 && accountPlayerIds.Contains(game.CurrentDeal!.Seats[award.SeatIndex].Player.Id));
        Assert.Equal(accountWinners, hands.Count(hand => hand.Win is not null));
        Assert.All(hands.Where(hand => hand.Win is not null), hand => Assert.True(hand.Win!.ChipsWon > 0));
    }
}
