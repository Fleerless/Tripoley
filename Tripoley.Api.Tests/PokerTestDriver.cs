using Tripoley.Api.Rooms;
using Tripoley.Engine;

namespace Tripoley.Api.Tests;

/// <summary>
/// Plays a room's poker phase straight through to the Michigan round: every seat separates
/// the first five cards of its hand, the table checks the pot down, and everyone confirms
/// the showdown. Used by tests that only care about reaching the Michigan phase.
/// </summary>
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

    public static void DriveToShowdownGate(Room room)
    {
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

    public static string UserIdOfSeat(Room room, int seatIndex) =>
        UserIdOf(room, room.Game!.CurrentDeal!.Seats[seatIndex]);

    private static string UserIdOf(Room room, Seat seat) =>
        room.Members().First(member => member.Player.Id == seat.Player.Id).UserId;
}
