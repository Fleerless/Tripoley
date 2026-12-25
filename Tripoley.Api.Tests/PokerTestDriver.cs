using Tripoley.Api.Rooms;
using Tripoley.Engine;

namespace Tripoley.Api.Tests;

internal static class PokerTestDriver
{
    public static void DriveToMichigan(Room room)
    {
        DriveToShowdownGate(room);

        Game game = room.Game!;
        foreach (RoomMember member in room.Members())
        {
            if (game.GamePhase != GamePhase.PokerInProgress) break;
            room.ConfirmPokerResult(member.UserId);
        }
    }

    public static void DriveThroughDealTransition(Room room)
    {
        while (room.AdvanceTransitionIfDue()) { }
    }

    public static void AnteAll(Room room)
    {
        foreach (RoomMember member in room.Members())
            room.TryAnte(member.UserId);
    }

    public static void DriveToShowdownGate(Room room)
    {
        DriveThroughDealTransition(room);

        Game game = room.Game!;
        if (game.GamePhase != GamePhase.PokerInProgress) return;

        foreach (Seat seat in game.CurrentDeal!.Seats)
            room.TrySelectPokerCards(UserIdOf(room, seat), seat.Hand.Cards.Take(5).ToList());

        while (game.CurrentPokerRound!.Phase == PokerPhase.Betting)
        {
            Seat actor = game.CurrentDeal!.Seats[game.CurrentPokerRound.CurrentActorIndex];
            room.TryPokerAction(UserIdOf(room, actor), PokerActionType.Check, 0);
        }
    }

    public static void PlayMichiganToSettlement(Room room)
    {
        DriveToMichigan(room);
        Game game = room.Game!;
        while (game.GamePhase == GamePhase.MichiganRummyInProgress)
        {
            (string userId, Card card) = NextLegalMove(room, game);
            room.TryPlayCard(userId, card);
        }
    }

    private static (string UserId, Card Card) NextLegalMove(Room room, Game game)
    {
        MichiganRound round = game.CurrentMichiganRound!;
        IReadOnlyList<Seat> seats = game.CurrentDeal!.Seats;

        if (round.Phase == RoundPhase.RunInProgress && round.LastPlayedCard is { } last && last.Rank != Rank.Ace)
        {
            Card next = new(last.Suit, last.Rank + 1);
            Seat holder = seats.First(seat => seat.Hand.Cards.Contains(next));
            return (UserIdOf(room, holder), next);
        }

        Seat leader = seats[round.CurrentLeaderIndex];
        IEnumerable<Card> candidates = round.Phase == RoundPhase.RunStopped && round.LastPlayedCard is { } stop
            ? leader.Hand.Cards.Where(card => card.Suit != stop.Suit)
            : leader.Hand.Cards;
        Card lead = candidates.OrderBy(card => card.Suit).ThenBy(card => card.Rank).First();
        return (UserIdOf(room, leader), lead);
    }

    public static string UserIdOfSeat(Room room, int seatIndex) =>
        UserIdOf(room, room.Game!.CurrentDeal!.Seats[seatIndex]);

    private static string UserIdOf(Room room, Seat seat) =>
        room.Members().First(member => member.Player.Id == seat.Player.Id).UserId;
}
