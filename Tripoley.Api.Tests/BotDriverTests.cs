using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Tripoley.Api.Bots;
using Tripoley.Api.Hubs;
using Tripoley.Api.Projections;
using Tripoley.Api.Rooms;
using Tripoley.Engine;

namespace Tripoley.Api.Tests;

public class BotDriverTests
{
    [Fact]
    public async Task DriveRoomAsync_WithAHumanAndABot_PlaysAFullGameToCompletion()
    {
        FakeTimeProvider time = new();
        InMemoryRoomRegistry registry = new(time, TimeSpan.Zero, TimeSpan.Zero, new Random(1));
        Room room = registry.Create();
        room.AddMember("human", "Jeff");
        room.SetReady("human", true);
        room.AddBot();
        room.SetBotAggression(1.0);
        Assert.True(room.StartGame());

        var hub = Substitute.For<IHubContext<GameHub>>();
        BotDriver driver = new(registry, hub, TestServices.Settlement(), time, new Random(1));

        int safety = 0;
        while (room.State == RoomState.InProgress && safety++ < 10000)
        {
            while (room.AdvanceTransitionIfDue()) { }
            await driver.DriveRoomAsync(room);
            DriveHuman(room, "human");
            if (room.Game!.GamePhase == GamePhase.WaitingForDeal)
                room.AdvanceToNextDeal();
        }

        Assert.Equal(RoomState.Completed, room.State);
    }

    private static void DriveHuman(Room room, string userId)
    {
        Game game = room.Game!;
        if (game.GamePhase == GamePhase.AwaitingAntes)
        {
            room.TryAnte(userId);
            return;
        }
        if (game.CurrentDeal is not { } deal) return;
        int seat = SeatOf(room, userId, deal);
        if (seat < 0) return;

        switch (game.GamePhase)
        {
            case GamePhase.MichiganRummyInProgress:
                if (MichiganMoves.CurrentTurnSeat(game.CurrentMichiganRound, deal) == seat)
                {
                    var legal = MichiganMoves.LegalPlays(game.CurrentMichiganRound, deal.Seats[seat].Hand, seat);
                    room.TryPlayCard(userId, BotPlayer.LowestLegal(legal, game.DealNumber));
                }
                break;

            case GamePhase.PokerInProgress:
                PokerRound round = game.CurrentPokerRound!;
                if (round.Phase == PokerPhase.SelectingCards && round.SelectedCards(seat) is null)
                    room.TrySelectPokerCards(userId, BotPlayer.BestPokerHand(deal.Seats[seat].Hand.Cards));
                else if (round.Phase == PokerPhase.Betting && round.CurrentActorIndex == seat)
                {
                    var legal = round.LegalActions(seat);
                    PokerActionType action = legal.Contains(PokerActionType.Check) ? PokerActionType.Check
                        : legal.Contains(PokerActionType.Call) ? PokerActionType.Call
                        : PokerActionType.Fold;
                    room.TryPokerAction(userId, action, 0);
                }
                else if (round.Phase == PokerPhase.AwaitingConfirmation)
                    room.ConfirmPokerResult(userId);
                break;
        }
    }

    private static int SeatOf(Room room, string userId, Deal deal)
    {
        RoomMember? member = room.Members().FirstOrDefault(m => m.UserId == userId);
        if (member is null) return -1;
        for (int i = 0; i < deal.Seats.Count; i++)
            if (deal.Seats[i].Player.Id == member.Player.Id) return i;
        return -1;
    }
}
