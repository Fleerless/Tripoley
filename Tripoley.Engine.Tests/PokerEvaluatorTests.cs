namespace Tripoley.Engine.Tests;

public class PokerEvaluatorTests
{
    [Theory]
    [InlineData("Ac Kc Qc Jc Tc", PokerCategory.StraightFlush)]
    [InlineData("9h 9d 9s 9c 2h", PokerCategory.FourOfAKind)]
    [InlineData("8h 8d 8s 3c 3h", PokerCategory.FullHouse)]
    [InlineData("2c 5c 9c Jc Kc", PokerCategory.Flush)]
    [InlineData("4d 5h 6s 7c 8d", PokerCategory.Straight)]
    [InlineData("Qh Qd Qs 2c 7h", PokerCategory.ThreeOfAKind)]
    [InlineData("Jh Jd 4s 4c 9h", PokerCategory.TwoPair)]
    [InlineData("Ah Ad 5s 9c Kh", PokerCategory.Pair)]
    [InlineData("Ah Qd 9s 7c 2h", PokerCategory.HighCard)]
    public void Evaluate_ClassifiesEachCategory(string cards, PokerCategory expected) =>
        Assert.Equal(expected, PokerEvaluator.Evaluate(Hand(cards)).Category);

    [Fact]
    public void Evaluate_WheelAceThroughFive_IsAStraight() =>
        Assert.Equal(PokerCategory.Straight, PokerEvaluator.Evaluate(Hand("Ah 2d 3s 4c 5h")).Category);

    [Fact]
    public void Evaluate_Wheel_IsTheLowestStraight() =>
        Assert.True(Compare("Ah 2d 3s 4c 5h", "2d 3s 4c 5h 6d") < 0);

    [Fact]
    public void Evaluate_AceHighStraight_BeatsKingHighStraight() =>
        Assert.True(Compare("Th Jd Qs Kc Ah", "9h Td Js Qc Kh") > 0);

    [Fact]
    public void Evaluate_Flush_BeatsStraight() =>
        Assert.True(Compare("2c 5c 9c Jc Kc", "4d 5h 6s 7c 8d") > 0);

    [Fact]
    public void Evaluate_StraightFlush_BeatsFourOfAKind() =>
        Assert.True(Compare("Ac Kc Qc Jc Tc", "9h 9d 9s 9c 2h") > 0);

    [Fact]
    public void Evaluate_HigherPair_BeatsLowerPair() =>
        Assert.True(Compare("Kh Kd 2s 7c 9h", "Qh Qd 2s 7c 9h") > 0);

    [Fact]
    public void Evaluate_SamePair_HigherKickerWins() =>
        Assert.True(Compare("Kh Kd Ac 7s 2h", "Ks Kc Qd 7h 2s") > 0);

    [Fact]
    public void Evaluate_IdenticalRanksDifferentSuits_TieExactly() =>
        Assert.Equal(0, Compare("Ah Kh Qh Jc 9d", "As Ks Qs Jd 9c"));

    [Theory]
    [InlineData("Ah Kh Qh")]
    [InlineData("Ah Kh Qh Jc 9d 8s")]
    public void Evaluate_WhenNotExactlyFiveCards_Throws(string cards) =>
        Assert.ThrowsAny<ArgumentException>(() => PokerEvaluator.Evaluate(Hand(cards)));

    private static int Compare(string a, string b) =>
        PokerEvaluator.Evaluate(Hand(a)).CompareTo(PokerEvaluator.Evaluate(Hand(b)));

    private static IReadOnlyList<Card> Hand(string cards) =>
        cards.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(ParseCard).ToList();

    private static Card ParseCard(string token)
    {
        Rank rank = token[0] switch
        {
            '2' => Rank.Two,
            '3' => Rank.Three,
            '4' => Rank.Four,
            '5' => Rank.Five,
            '6' => Rank.Six,
            '7' => Rank.Seven,
            '8' => Rank.Eight,
            '9' => Rank.Nine,
            'T' => Rank.Ten,
            'J' => Rank.Jack,
            'Q' => Rank.Queen,
            'K' => Rank.King,
            'A' => Rank.Ace,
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
