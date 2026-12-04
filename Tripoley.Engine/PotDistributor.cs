namespace Tripoley.Engine;

public sealed record PotDistribution(IReadOnlyDictionary<int, int> Payouts, int Carryover);

public static class PotDistributor
{
    public static PotDistribution Distribute(int potTotal, IReadOnlyDictionary<int, PokerHandRank> contenders)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(potTotal);
        ArgumentNullException.ThrowIfNull(contenders);
        if (contenders.Count == 0)
            throw new ArgumentException("At least one contender is required.", nameof(contenders));

        PokerHandRank best = contenders.Values.Max()!;
        List<int> winners = [.. contenders
            .Where(entry => entry.Value.CompareTo(best) == 0)
            .Select(entry => entry.Key)];

        int share = potTotal / winners.Count;
        int carryover = potTotal % winners.Count;

        Dictionary<int, int> payouts = [];
        if (share > 0)
            foreach (int seat in winners)
                payouts[seat] = share;

        return new PotDistribution(payouts, carryover);
    }
}
