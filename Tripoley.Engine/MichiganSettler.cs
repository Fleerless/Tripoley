namespace Tripoley.Engine;

public static class MichiganSettler
{
    public static MichiganSettlement Settle(Deal deal, MichiganRound round, ChipPools pools)
    {
        ArgumentNullException.ThrowIfNull(deal);
        ArgumentNullException.ThrowIfNull(round);
        ArgumentNullException.ThrowIfNull(pools);

        var payments = new List<MichiganPayment>();

        if (round.WinnerIndex is int winnerIndex)
        {
            Player winner = deal.Seats[winnerIndex].Player;

            int kittyChips = pools.Get(ChipPoolType.Kitty).ChipCount;
            pools.ClaimChips(ChipPoolType.Kitty, winner);

            for (int i = 0; i < deal.Seats.Count; i++)
            {
                if (i == winnerIndex) continue;

                Player player = deal.Seats[i].Player;
                int remainingCards = deal.Seats[i].Hand.CardsRemaining;

                int paid = CollectPerCard(player, remainingCards, winner.AddChips);
                if (paid > 0) payments.Add(new MichiganPayment(i, paid));
            }

            return new MichiganSettlement(winnerIndex, kittyChips, payments);
        }

        ChipPool kitty = pools.Get(ChipPoolType.Kitty);
        int kittyBefore = kitty.ChipCount;
        for (int i = 0; i < deal.Seats.Count; i++)
        {
            Seat seat = deal.Seats[i];
            int paid = CollectPerCard(seat.Player, seat.Hand.CardsRemaining, kitty.AddChips);
            if (paid > 0) payments.Add(new MichiganPayment(i, paid));
        }

        return new MichiganSettlement(null, kitty.ChipCount - kittyBefore, payments);
    }

    private static int CollectPerCard(Player payer, int cardCount, Action<int> deposit)
    {
        int payment = Math.Min(cardCount, payer.ChipCount);
        payer.TryRemoveChips(payment);
        deposit(payment);
        return payment;
    }
}
