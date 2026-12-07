namespace Tripoley.Api.Projections;

using Tripoley.Engine;

public static class MichiganMoves
{
    public static int? CurrentTurnSeat(MichiganRound? round, Deal? deal)
    {
        if (round is null || deal is null) return null;
        return round.Phase switch
        {
            RoundPhase.AwaitingOpeningLead or RoundPhase.RunStopped => round.CurrentLeaderIndex,
            RoundPhase.RunInProgress when round.LastPlayedCard is { } last && last.Rank != Rank.Ace =>
                HolderOfNextCard(deal, new Card(last.Suit, last.Rank + 1)),
            _ => null,
        };
    }

    public static IEnumerable<Card> LegalPlays(MichiganRound? round, Hand hand, int seatIndex) =>
        round?.Phase switch
        {
            RoundPhase.AwaitingOpeningLead when seatIndex == round.CurrentLeaderIndex =>
                hand.Cards.Where(card => RunEngine.CanLeadRun(hand, card)),
            RoundPhase.RunStopped when seatIndex == round.CurrentLeaderIndex && round.LastPlayedCard is { } stop =>
                hand.Cards.Where(card => RunEngine.CanLeadWithCardAfterStop(hand, card, stop.Suit)),
            RoundPhase.RunInProgress when round.LastPlayedCard is { } last =>
                hand.Cards.Where(card => RunEngine.IsLegalNextCard(last, card)),
            _ => [],
        };

    private static int? HolderOfNextCard(Deal deal, Card next)
    {
        for (int index = 0; index < deal.Seats.Count; index++)
            if (deal.Seats[index].Hand.Cards.Contains(next)) return index;
        return null;
    }
}
