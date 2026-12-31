namespace Tripoley.Engine;

public sealed record PokerSettlementResult(IReadOnlyList<PokerAward>? Awards, PokerRoundResolved Resolved);

public static class PokerSettler
{
    public static PokerSettlementResult Settle(Deal deal, PokerRound round, ChipPools pools)
    {
        ArgumentNullException.ThrowIfNull(deal);
        ArgumentNullException.ThrowIfNull(round);
        ArgumentNullException.ThrowIfNull(pools);

        int[] dealtIn = [.. Enumerable.Range(0, deal.Seats.Count)];

        if (round.ContenderCount == 1)
        {
            int winnerSeat = round.WinnerIndex!.Value;
            int potChips = pools.Pot.ChipCount;
            pools.Pot.Award(deal.Seats[winnerSeat].Player, potChips);
            return new PokerSettlementResult(
                null,
                new PokerRoundResolved(dealtIn, [new PokerSeatResult(winnerSeat, potChips, null, 0)]));
        }

        IReadOnlyDictionary<int, PokerHandRank> contenders = round.Contenders();
        PotDistribution distribution = PotDistributor.Distribute(pools.Pot.ChipCount, contenders);
        var awards = new List<PokerAward>();
        var winners = new List<PokerSeatResult>();
        foreach (int seatIndex in contenders.Keys)
        {
            int chips = distribution.Payouts.GetValueOrDefault(seatIndex);
            if (chips > 0)
            {
                pools.Pot.Award(deal.Seats[seatIndex].Player, chips);
                PokerHandRank rank = contenders[seatIndex];
                int beaten = contenders.Values.Count(other => other.CompareTo(rank) < 0);
                winners.Add(new PokerSeatResult(seatIndex, chips, rank.Category, beaten));
            }
            awards.Add(new PokerAward(seatIndex, chips, round.SelectedCards(seatIndex)!));
        }
        return new PokerSettlementResult(awards, new PokerRoundResolved(dealtIn, winners));
    }
}
