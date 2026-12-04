namespace Tripoley.Engine.Tests;

public class PotDistributorTests
{
    [Fact]
    public void Distribute_SingleBestHand_TakesTheWholePot()
    {
        var contenders = new Dictionary<int, PokerHandRank>
        {
            [0] = Rank("Ah Ad Ac As Kh"),   // four of a kind
            [2] = Rank("2c 5c 9c Jc Kc"),   // flush
        };

        PotDistribution result = PotDistributor.Distribute(potTotal: 9, contenders);

        Assert.Equal(9, Assert.Contains(0, result.Payouts));
        Assert.DoesNotContain(2, result.Payouts);
        Assert.Equal(0, result.Carryover);
    }

    [Fact]
    public void Distribute_FoldedContributionsAreAlreadyInTheTotal_AndGoToTheWinner()
    {
        // The caller folds the pot total in; folded seats simply are not contenders.
        var contenders = new Dictionary<int, PokerHandRank>
        {
            [1] = Rank("Th Jd Qs Kc Ah"),   // ace-high straight, only contender
        };

        PotDistribution result = PotDistributor.Distribute(potTotal: 12, contenders);

        Assert.Equal(12, Assert.Contains(1, result.Payouts));
        Assert.Equal(0, result.Carryover);
    }

    [Fact]
    public void Distribute_TwoWayTie_SplitsEvenlyWithNoRemainder()
    {
        var contenders = new Dictionary<int, PokerHandRank>
        {
            [0] = Rank("Ah Kh Qh Jc 9d"),
            [1] = Rank("As Ks Qs Jd 9c"),   // identical ranks, exact tie
        };

        PotDistribution result = PotDistributor.Distribute(potTotal: 8, contenders);

        Assert.Equal(4, Assert.Contains(0, result.Payouts));
        Assert.Equal(4, Assert.Contains(1, result.Payouts));
        Assert.Equal(0, result.Carryover);
    }

    [Fact]
    public void Distribute_TiedPotWithOddChip_LeavesTheRemainderAsCarryover()
    {
        var contenders = new Dictionary<int, PokerHandRank>
        {
            [0] = Rank("Ah Kh Qh Jc 9d"),
            [3] = Rank("As Ks Qs Jd 9c"),   // exact tie
        };

        PotDistribution result = PotDistributor.Distribute(potTotal: 9, contenders);

        Assert.Equal(4, Assert.Contains(0, result.Payouts));
        Assert.Equal(4, Assert.Contains(3, result.Payouts));
        Assert.Equal(1, result.Carryover);
    }

    [Fact]
    public void Distribute_ThreeWayTie_SplitsAndCarriesTheOddChips()
    {
        var contenders = new Dictionary<int, PokerHandRank>
        {
            [0] = Rank("Ah Kh Qh Jc 9d"),
            [1] = Rank("As Ks Qs Jd 9c"),
            [2] = Rank("Ad Kd Qd Jh 9s"),   // all identical ranks
        };

        PotDistribution result = PotDistributor.Distribute(potTotal: 11, contenders);

        Assert.All(new[] { 0, 1, 2 }, seat => Assert.Equal(3, Assert.Contains(seat, result.Payouts)));
        Assert.Equal(2, result.Carryover);
    }

    [Fact]
    public void Distribute_OnlyTopRankedContendersShareThePot()
    {
        var contenders = new Dictionary<int, PokerHandRank>
        {
            [0] = Rank("Kh Kd Qh Jc 9d"),   // pair of kings
            [1] = Rank("Ks Kc Qs Jd 9c"),   // pair of kings, same kickers (tied best)
            [2] = Rank("2c 3d 5s 7h 9h"),   // high card, loses
        };

        PotDistribution result = PotDistributor.Distribute(potTotal: 10, contenders);

        Assert.Equal(5, Assert.Contains(0, result.Payouts));
        Assert.Equal(5, Assert.Contains(1, result.Payouts));
        Assert.DoesNotContain(2, result.Payouts);
        Assert.Equal(0, result.Carryover);
    }

    [Fact]
    public void Distribute_PotSmallerThanWinnerCount_PaysNobodyAndCarriesTheWholePot()
    {
        var contenders = new Dictionary<int, PokerHandRank>
        {
            [0] = Rank("Ah Kh Qh Jc 9d"),
            [1] = Rank("As Ks Qs Jd 9c"),
            [2] = Rank("Ad Kd Qd Jh 9s"),   // three-way exact tie, pot of 2 cannot split
        };

        PotDistribution result = PotDistributor.Distribute(potTotal: 2, contenders);

        Assert.Empty(result.Payouts);
        Assert.Equal(2, result.Carryover);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(100)]
    public void Distribute_ConservesChips(int potTotal)
    {
        var contenders = new Dictionary<int, PokerHandRank>
        {
            [0] = Rank("Ah Kh Qh Jc 9d"),
            [1] = Rank("As Ks Qs Jd 9c"),
            [2] = Rank("Ad Kd Qd Jh 9s"),
        };

        PotDistribution result = PotDistributor.Distribute(potTotal, contenders);

        Assert.Equal(potTotal, result.Payouts.Values.Sum() + result.Carryover);
    }

    private static PokerHandRank Rank(string cards) => PokerEvaluator.Evaluate(Hand(cards));

    private static IReadOnlyList<Card> Hand(string cards) =>
        cards.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(ParseCard).ToList();

    private static Card ParseCard(string token)
    {
        Rank rank = token[0] switch
        {
            '2' => Tripoley.Engine.Rank.Two,
            '3' => Tripoley.Engine.Rank.Three,
            '4' => Tripoley.Engine.Rank.Four,
            '5' => Tripoley.Engine.Rank.Five,
            '6' => Tripoley.Engine.Rank.Six,
            '7' => Tripoley.Engine.Rank.Seven,
            '8' => Tripoley.Engine.Rank.Eight,
            '9' => Tripoley.Engine.Rank.Nine,
            'T' => Tripoley.Engine.Rank.Ten,
            'J' => Tripoley.Engine.Rank.Jack,
            'Q' => Tripoley.Engine.Rank.Queen,
            'K' => Tripoley.Engine.Rank.King,
            'A' => Tripoley.Engine.Rank.Ace,
            _ => throw new FormatException($"Unknown rank in '{token}'."),
        };
        Suit suit = char.ToUpperInvariant(token[1]) switch
        {
            'C' => Suit.Clubs,
            'D' => Suit.Diamonds,
            'H' => Suit.Hearts,
            'S' => Suit.Spades,
            _ => throw new FormatException($"Unknown suit in '{token}'."),
        };
        return new Card(suit, rank);
    }
}
