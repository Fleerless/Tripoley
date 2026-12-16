namespace Tripoley.Api.Bots;

using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Tripoley.Api.Hubs;
using Tripoley.Api.Projections;
using Tripoley.Api.Rooms;
using Tripoley.Engine;

public sealed class BotDriver(
    IRoomRegistry registry,
    IHubContext<GameHub> hub,
    WalletSettlementService settlement,
    TimeProvider time,
    Random? random = null) : BackgroundService
{
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(700);
    private readonly Random _random = random ?? Random.Shared;

    private abstract record BotAction;
    private sealed record PlayMove(string UserId, Card Card) : BotAction;
    private sealed record SelectMove(string UserId, IReadOnlyList<Card> Cards) : BotAction;
    private sealed record BetMove(string UserId, PokerActionType Action, int Amount) : BotAction;
    private sealed record ConfirmMove(IReadOnlyList<string> UserIds) : BotAction;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Tick, time);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                foreach (Room room in registry.InProgressRooms())
                {
                    if (room.HasConnectedHuman())
                        await DriveRoomAsync(room);
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    public async Task DriveRoomAsync(Room room)
    {
        double aggression = room.BotAggression;
        BotAction? action = room.ReadGame((game, members) => Decide(game, members, aggression, _random));

        switch (action)
        {
            case PlayMove move:
                if (!room.TryPlayCard(move.UserId, move.Card)) return;
                if (room.AdvanceToNextDeal())
                {
                    await settlement.SettleAsync(room);
                    await GameBroadcaster.BroadcastProgressAsync(hub.Clients, room);
                    return;
                }
                break;

            case SelectMove move:
                if (!room.TrySelectPokerCards(move.UserId, move.Cards)) return;
                break;

            case BetMove move:
                if (!room.TryPokerAction(move.UserId, move.Action, move.Amount)) return;
                break;

            case ConfirmMove move:
                foreach (string userId in move.UserIds)
                    room.ConfirmPokerResult(userId);
                bool stillAtGate = room.ReadGame(
                    (game, _) => game.CurrentPokerRound?.Phase == PokerPhase.AwaitingConfirmation);
                if (stillAtGate) return;
                break;

            default:
                return;
        }

        await GameBroadcaster.BroadcastGameStateAsync(hub.Clients, room);
    }

    private static int ActiveOpponentCount(PokerRound round, int seatCount)
    {
        int active = 0;
        for (int seat = 0; seat < seatCount; seat++)
            if (!round.HasFolded(seat)) active++;
        return Math.Max(0, active - 1);
    }

    private static BotAction? Decide(Game game, IReadOnlyList<RoomMember> members, double aggression, Random random)
    {
        if (game.CurrentDeal is not { } deal) return null;

        string? BotUserIdForSeat(int seat)
        {
            Guid playerId = deal.Seats[seat].Player.Id;
            return members.FirstOrDefault(member => member.IsBot && member.Player.Id == playerId)?.UserId;
        }

        switch (game.GamePhase)
        {
            case GamePhase.MichiganRummyInProgress:
                if (MichiganMoves.CurrentTurnSeat(game.CurrentMichiganRound, deal) is int turn
                    && BotUserIdForSeat(turn) is { } playUser)
                {
                    var legal = MichiganMoves.LegalPlays(game.CurrentMichiganRound, deal.Seats[turn].Hand, turn);
                    return new PlayMove(playUser, BotPlayer.LowestLegal(legal, game.DealNumber));
                }
                return null;

            case GamePhase.PokerInProgress:
                if (game.CurrentPokerRound is not { } round) return null;
                switch (round.Phase)
                {
                    case PokerPhase.SelectingCards:
                        for (int seat = 0; seat < deal.Seats.Count; seat++)
                            if (round.SelectedCards(seat) is null && BotUserIdForSeat(seat) is { } selectUser)
                                return new SelectMove(selectUser, BotPlayer.BestPokerHand(deal.Seats[seat].Hand.Cards));
                        return null;

                    case PokerPhase.Betting:
                        int actor = round.CurrentActorIndex;
                        if (BotUserIdForSeat(actor) is { } betUser && round.SelectedCards(actor) is not null)
                        {
                            var context = new PokerBettingContext(
                                deal.Seats[actor].Hand.Cards,
                                ActiveOpponentCount(round, deal.Seats.Count),
                                round.LegalActions(actor),
                                game.Pools.Pot.ChipCount,
                                game.Pools.Pot.AmountToCall(actor),
                                round.BetLimit,
                                deal.Seats[actor].Player.ChipCount,
                                game.Pools.Pot.CommittedBy(actor),
                                aggression,
                                random);
                            var (botAction, amount) = BotPlayer.PokerAction(context);
                            return new BetMove(betUser, botAction, amount);
                        }
                        return null;

                    case PokerPhase.AwaitingConfirmation:
                        var botUserIds = new List<string>();
                        for (int seat = 0; seat < deal.Seats.Count; seat++)
                            if (BotUserIdForSeat(seat) is { } confirmUser)
                                botUserIds.Add(confirmUser);
                        return botUserIds.Count > 0 ? new ConfirmMove(botUserIds) : null;

                    default:
                        return null;
                }

            default:
                return null;
        }
    }
}
