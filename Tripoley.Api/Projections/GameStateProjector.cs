namespace Tripoley.Api.Projections;

using Tripoley.Engine;
using Tripoley.Api.Contracts;

public static class GameStateProjector
{
    public static GameStateView ToGameStateView(Game game,
        IReadOnlyDictionary<Guid, bool>? connectedByPlayerId = null,
        IReadOnlySet<Guid>? botPlayerIds = null,
        int? anteSecondsRemaining = null)
    {
        var pools = Enum.GetValues<ChipPoolType>().Select(type => new PoolView(type, game.Pools.Get(type).ChipCount)).ToList();
        var round = game.GamePhase == GamePhase.GameComplete ? null : game.CurrentMichiganRound;
        var heartsAwards = game.GamePhase == GamePhase.GameComplete || game.CurrentHeartsAwards is null
            ? null
            : game.CurrentHeartsAwards
                .Select(award => new HeartsAwardView(
                    award.Pool, award.SeatIndex, award.Chips, award.Cards.Select(ToCardDto).ToList()))
                .ToList();
        IReadOnlyList<PlayerSeatView> seats = game.CurrentDeal is null
            ? []
            : game.CurrentDeal.Seats.Select((seat, index) => new PlayerSeatView(
                index, seat.Player.Name, seat.Player.ChipCount, seat.Hand.CardsRemaining,
                PresenceOf(game, seat.Player.Id, connectedByPlayerId, botPlayerIds),
                botPlayerIds?.Contains(seat.Player.Id) ?? false)).ToList();

        return new GameStateView(
            game.GamePhase,
            round?.Phase,
            round?.CurrentLeaderIndex,
            MichiganMoves.CurrentTurnSeat(round, game.CurrentDeal),
            round?.LastPlayedCard is { } card ? ToCardDto(card) : null,
            NextCard(round),
            round?.WinnerIndex,
            pools,
            seats,
            game.DealNumber,
            heartsAwards,
            ToPokerStateView(game),
            ToPokerShowdownView(game),
            ToMichiganSummaryView(game),
            ToAnteGateView(game, anteSecondsRemaining));
    }

    private static AnteGateView? ToAnteGateView(Game game, int? secondsRemaining)
    {
        if (game.GamePhase != GamePhase.AwaitingAntes || game.CurrentDeal is not { } deal) return null;

        var seatsOwing = deal.Seats
            .Select((seat, index) => (index, owes: game.OwesAnte(seat.Player.Id)))
            .Where(entry => entry.owes)
            .Select(entry => entry.index)
            .ToList();

        return new AnteGateView(game.Pools.AnteCost, seatsOwing, secondsRemaining);
    }

    private static PokerStateView? ToPokerStateView(Game game)
    {
        if (game.GamePhase != GamePhase.PokerInProgress
            || game.CurrentPokerRound is not { } round
            || game.CurrentDeal is not { } deal)
        {
            return null;
        }

        Pot pot = game.Pools.Pot;
        var seats = deal.Seats
            .Select((_, index) => new PokerSeatView(
                index, pot.CommittedBy(index), round.HasFolded(index), round.SelectedCards(index) is not null))
            .ToList();

        int? actor = round.Phase == PokerPhase.Betting ? round.CurrentActorIndex : null;
        return new PokerStateView(round.Phase, pot.ChipCount, pot.CurrentBet, round.BetLimit, actor, seats);
    }

    private static PokerShowdownView? ToPokerShowdownView(Game game)
    {
        if (game.GamePhase != GamePhase.PokerInProgress || game.CurrentPokerAwards is not { } awards)
        {
            return null;
        }

        var views = awards
            .Select(award => new PokerAwardView(award.SeatIndex, award.Chips,
                award.Hand.Select(ToCardDto).ToList(), PokerEvaluator.Evaluate(award.Hand).Category))
            .ToList();
        return new PokerShowdownView(views, game.Pools.Pot.ChipCount);
    }

    private static MichiganSummaryView? ToMichiganSummaryView(Game game)
    {
        if (game.GamePhase != GamePhase.MichiganComplete || game.CurrentMichiganSettlement is not { } settlement)
        {
            return null;
        }

        var payments = settlement.Payments.Select(p => new MichiganPaymentView(p.SeatIndex, p.Chips)).ToList();
        int chipsWon = settlement.WinnerSeatIndex is null
            ? settlement.KittyChips
            : settlement.KittyChips + settlement.Payments.Sum(p => p.Chips);
        return new MichiganSummaryView(settlement.WinnerSeatIndex, chipsWon, payments);
    }

    private static SeatPresence PresenceOf(Game game, Guid playerId, IReadOnlyDictionary<Guid, bool>? connectedByPlayerId, IReadOnlySet<Guid>? botPlayerIds)
    {
        if (botPlayerIds?.Contains(playerId) == true) return SeatPresence.Active;
        if (game.IsAbandoned(playerId)) return SeatPresence.Abandoned;
        return connectedByPlayerId?.GetValueOrDefault(playerId, false) == true
            ? SeatPresence.Active
            : SeatPresence.Away;
    }

    private static CardDto? NextCard(MichiganRound? round) =>
        round is { Phase: RoundPhase.RunInProgress, LastPlayedCard: { } last } && last.Rank != Rank.Ace
            ? new CardDto(last.Suit, last.Rank + 1)
            : null;
    public static SelfView ToSelfView(Game game, Guid viewerId)
    {
        var deal = game.CurrentDeal;
        int seatIndex = deal is null ? -1 : IndexOfSeat(deal, viewerId);
        if (deal is null || seatIndex < 0) return new SelfView(null, [], [], null, []);

        var seat = deal.Seats[seatIndex];
        var hand = seat.Hand.Cards.Select(ToCardDto).ToList();
        var legalPlays = MichiganMoves.LegalPlays(game.CurrentMichiganRound, seat.Hand, seatIndex).Select(ToCardDto).ToList();

        IReadOnlyList<CardDto>? pokerSelection = game.GamePhase == GamePhase.PokerInProgress
            ? game.CurrentPokerRound?.SelectedCards(seatIndex)?.Select(ToCardDto).ToList()
            : null;
        IReadOnlyList<PokerActionType> legalPokerActions = game.CurrentPokerRound?.LegalActions(seatIndex) ?? [];

        return new SelfView(seatIndex, hand, legalPlays, pokerSelection, legalPokerActions);
    }

    private static int IndexOfSeat(Deal deal, Guid viewerId)
    {
        for (int index = 0; index < deal.Seats.Count; index++)
            if (deal.Seats[index].Player.Id == viewerId) return index;
        return -1;
    }

    public static CardDto ToCardDto(Card card)
    {
        return new CardDto(card.Suit, card.Rank);
    }
}