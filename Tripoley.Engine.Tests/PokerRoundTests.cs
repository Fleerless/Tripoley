namespace Tripoley.Engine.Tests;

public class PokerRoundTests
{
    [Fact]
    public void Constructor_WhenDealIsNull_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new PokerRound(null!, new ChipPools().Pot, 0, 10));

    [Fact]
    public void Constructor_WhenPotIsNull_Throws()
    {
        (Deal deal, _, _) = CreateContext(100, 100);
        Assert.Throws<ArgumentNullException>(() => new PokerRound(deal, null!, 0, 10));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    public void Constructor_WhenFirstActorIsOutOfRange_Throws(int firstActor)
    {
        (Deal deal, _, ChipPools pools) = CreateContext(100, 100);
        Assert.Throws<ArgumentOutOfRangeException>(() => new PokerRound(deal, pools.Pot, firstActor, 10));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Constructor_WhenBetLimitIsNotPositive_Throws(int betLimit)
    {
        (Deal deal, _, ChipPools pools) = CreateContext(100, 100);
        Assert.Throws<ArgumentOutOfRangeException>(() => new PokerRound(deal, pools.Pot, 0, betLimit));
    }

    [Fact]
    public void Constructor_StartsInSelectingCards()
    {
        (Deal deal, _, ChipPools pools) = CreateContext(100, 100);
        PokerRound round = new PokerRound(deal, pools.Pot, 1, 10);

        Assert.Equal(PokerPhase.SelectingCards, round.Phase);
        Assert.False(round.IsComplete);
    }

    [Fact]
    public void TrySelectCards_WhenAllSeatsSelect_AdvancesToBettingAtDealerLeft()
    {
        (Deal deal, _, ChipPools pools) = CreateContext(100, 100);
        PokerRound round = new PokerRound(deal, pools.Pot, 1, 10);

        SelectFor(round, deal, 0, "2c 3c 4c 5c 6c");
        Assert.Equal(PokerPhase.SelectingCards, round.Phase);
        SelectFor(round, deal, 1, "2d 3d 4d 5d 6d");

        Assert.Equal(PokerPhase.Betting, round.Phase);
        Assert.Equal(1, round.CurrentActorIndex);
    }

    [Fact]
    public void TrySelectCards_DoesNotRemoveTheCardsFromTheHand()
    {
        (Deal deal, _, ChipPools pools) = CreateContext(100, 100);
        PokerRound round = new PokerRound(deal, pools.Pot, 0, 10);
        IReadOnlyList<Card> five = Parse("2c 3c 4c 5c 6c");

        SelectFor(round, deal, 0, "2c 3c 4c 5c 6c");

        Assert.All(five, card => Assert.True(deal.Seats[0].Hand.Contains(card)));
        Assert.Equal(five, round.SelectedCards(0));
    }

    [Theory]
    [InlineData("2c 3c 4c 5c")]        // too few
    [InlineData("2c 3c 4c 5c 6c 7c")]  // too many
    [InlineData("2c 3c 4c 5c 5c")]     // duplicate
    public void TrySelectCards_WhenNotFiveDistinctCards_Rejected(string cards)
    {
        (Deal deal, _, ChipPools pools) = CreateContext(100, 100);
        PokerRound round = new PokerRound(deal, pools.Pot, 0, 10);
        foreach (Card card in Parse("2c 3c 4c 5c 6c 7c")) deal.Seats[0].Hand.AddCard(card);

        Assert.False(round.TrySelectCards(0, Parse(cards)));
        Assert.Null(round.SelectedCards(0));
    }

    [Fact]
    public void TrySelectCards_WhenACardIsNotInHand_Rejected()
    {
        (Deal deal, _, ChipPools pools) = CreateContext(100, 100);
        PokerRound round = new PokerRound(deal, pools.Pot, 0, 10);
        foreach (Card card in Parse("2c 3c 4c 5c")) deal.Seats[0].Hand.AddCard(card);

        Assert.False(round.TrySelectCards(0, Parse("2c 3c 4c 5c 6c")));
    }

    [Fact]
    public void TrySelectCards_WhenSeatAlreadySelected_Rejected()
    {
        (Deal deal, _, ChipPools pools) = CreateContext(100, 100);
        PokerRound round = new PokerRound(deal, pools.Pot, 0, 10);

        SelectFor(round, deal, 0, "2c 3c 4c 5c 6c");
        Assert.False(round.TrySelectCards(0, Parse("2c 3c 4c 5c 6c")));
    }

    [Fact]
    public void TryAction_BeforeBetting_Rejected()
    {
        (Deal deal, _, ChipPools pools) = CreateContext(100, 100);
        PokerRound round = new PokerRound(deal, pools.Pot, 0, 10);

        Assert.False(round.TryAction(0, PokerActionType.Check));
    }

    [Fact]
    public void TryAction_OutOfTurn_Rejected()
    {
        (PokerRound round, _, _, _) = StartBetting(betLimit: 10, firstActor: 0, 100, 100);

        Assert.False(round.TryAction(1, PokerActionType.Check));
        Assert.Equal(0, round.CurrentActorIndex);
    }

    [Fact]
    public void TryAction_CheckAround_ClosesToShowdown()
    {
        (PokerRound round, _, _, ChipPools pools) = StartBetting(betLimit: 10, firstActor: 1, 100, 100, 100);

        Assert.True(round.TryAction(1, PokerActionType.Check));
        Assert.True(round.TryAction(2, PokerActionType.Check));
        Assert.True(round.TryAction(0, PokerActionType.Check));

        Assert.Equal(PokerPhase.AwaitingConfirmation, round.Phase);
        Assert.Equal(0, pools.Get(ChipPoolType.Pot).ChipCount);
    }

    [Fact]
    public void TryAction_BetThenCall_ClosesAndMovesChipsLiveIntoThePot()
    {
        (PokerRound round, _, Player[] players, ChipPools pools) = StartBetting(betLimit: 10, firstActor: 0, 100, 100);

        Assert.True(round.TryAction(0, PokerActionType.Bet, 5));
        Assert.Equal(5, pools.Get(ChipPoolType.Pot).ChipCount);
        Assert.True(round.TryAction(1, PokerActionType.Call));

        Assert.Equal(PokerPhase.AwaitingConfirmation, round.Phase);
        Assert.Equal(10, pools.Get(ChipPoolType.Pot).ChipCount);
        Assert.Equal(95, players[0].ChipCount);
        Assert.Equal(95, players[1].ChipCount);
    }

    [Fact]
    public void TryAction_RaiseAndReRaiseOrbit_ClosesWhenActionReturnsToTheLastAggressor()
    {
        (PokerRound round, _, _, ChipPools pools) = StartBetting(betLimit: 10, firstActor: 0, 100, 100, 100);

        Assert.True(round.TryAction(0, PokerActionType.Bet, 5));
        Assert.True(round.TryAction(1, PokerActionType.Raise, 5));
        Assert.True(round.TryAction(2, PokerActionType.Call));
        Assert.Equal(PokerPhase.Betting, round.Phase);   // back to seat 0, who owes the raise
        Assert.True(round.TryAction(0, PokerActionType.Call));

        Assert.Equal(PokerPhase.AwaitingConfirmation, round.Phase);
        Assert.Equal(30, pools.Get(ChipPoolType.Pot).ChipCount);
    }

    [Fact]
    public void TryAction_InitialBetAboveTheLimit_Rejected()
    {
        (PokerRound round, _, _, ChipPools pools) = StartBetting(betLimit: 10, firstActor: 0, 100, 100);

        Assert.False(round.TryAction(0, PokerActionType.Bet, 11));
        Assert.Equal(0, pools.Pot.CurrentBet);
    }

    [Fact]
    public void TryAction_RaiseIncrementAboveTheLimit_Rejected()
    {
        (PokerRound round, _, _, _) = StartBetting(betLimit: 10, firstActor: 0, 100, 100);

        Assert.True(round.TryAction(0, PokerActionType.Bet, 10));
        Assert.False(round.TryAction(1, PokerActionType.Raise, 11));
    }

    [Fact]
    public void TryAction_CheckingWhenFacingABet_Rejected()
    {
        (PokerRound round, _, _, _) = StartBetting(betLimit: 10, firstActor: 0, 100, 100);

        Assert.True(round.TryAction(0, PokerActionType.Bet, 5));
        Assert.False(round.TryAction(1, PokerActionType.Check));
        Assert.False(round.TryAction(1, PokerActionType.Bet, 5));
    }

    [Fact]
    public void TryAction_ShortStackThatCannotCover_CanOnlyFold()
    {
        (PokerRound round, _, _, _) = StartBetting(betLimit: 10, firstActor: 0, 100, 3);

        Assert.True(round.TryAction(0, PokerActionType.Bet, 5));
        Assert.False(round.TryAction(1, PokerActionType.Call));
        Assert.False(round.TryAction(1, PokerActionType.Raise, 1));
        Assert.True(round.TryAction(1, PokerActionType.Fold));

        Assert.Equal(PokerPhase.Complete, round.Phase);
        Assert.Equal(0, round.WinnerIndex);
    }

    [Fact]
    public void TryAction_WhenAllButOneFold_CompletesUncontestedWithoutAGate()
    {
        (PokerRound round, _, _, ChipPools pools) = StartBetting(betLimit: 10, firstActor: 0, 100, 100, 100);

        Assert.True(round.TryAction(0, PokerActionType.Bet, 5));
        Assert.True(round.TryAction(1, PokerActionType.Fold));
        Assert.True(round.TryAction(2, PokerActionType.Fold));

        Assert.Equal(PokerPhase.Complete, round.Phase);
        Assert.Equal(0, round.WinnerIndex);
        Assert.Equal(5, pools.Get(ChipPoolType.Pot).ChipCount);
    }

    [Fact]
    public void Showdown_BestHandWinsAndEntersTheConfirmationGate()
    {
        (Deal deal, _, ChipPools pools) = CreateContext(100, 100, 100);
        PokerRound round = new PokerRound(deal, pools.Pot, 0, 10);
        SelectFor(round, deal, 0, "Kh Kd 2s 7c 9h");   // pair of kings
        SelectFor(round, deal, 1, "4d 5h 6s 7s 8d");   // straight, best
        SelectFor(round, deal, 2, "Ah Qd 9s 7h 2c");   // high card

        round.TryAction(0, PokerActionType.Check);
        round.TryAction(1, PokerActionType.Check);
        round.TryAction(2, PokerActionType.Check);

        Assert.Equal(PokerPhase.AwaitingConfirmation, round.Phase);
        Assert.Equal(1, round.WinnerIndex);
    }

    [Fact]
    public void Showdown_OnATie_TheFirstTiedSeatClockwiseFromDealerLeftLeads()
    {
        (Deal deal, _, ChipPools pools) = CreateContext(100, 100, 100);
        PokerRound round = new PokerRound(deal, pools.Pot, firstActorIndex: 2, betLimit: 10);
        SelectFor(round, deal, 0, "As Ks Qs Jd 9c");   // ties with seat 2
        SelectFor(round, deal, 1, "2c 3d 5s 7h 8h");   // loses
        SelectFor(round, deal, 2, "Ah Kh Qh Jc 9d");   // ties with seat 0

        round.TryAction(2, PokerActionType.Check);
        round.TryAction(0, PokerActionType.Check);
        round.TryAction(1, PokerActionType.Check);

        Assert.Equal(PokerPhase.AwaitingConfirmation, round.Phase);
        Assert.Equal(2, round.WinnerIndex);
    }

    [Fact]
    public void ConfirmationGate_CompletesOnlyWhenEveryLiveSeatHasConfirmed()
    {
        PokerRound round = ReachGate(100, 100, 100);

        round.Confirm(0);
        Assert.Equal(PokerPhase.AwaitingConfirmation, round.Phase);
        round.Confirm(1);
        Assert.Equal(PokerPhase.AwaitingConfirmation, round.Phase);
        round.Confirm(2);

        Assert.Equal(PokerPhase.Complete, round.Phase);
    }

    [Fact]
    public void ConfirmationGate_GhostConfirmationCountsLikeAClick()
    {
        PokerRound round = ReachGate(100, 100, 100);

        round.Confirm(0);
        round.GhostConfirm(1);
        round.Confirm(2);

        Assert.Equal(PokerPhase.Complete, round.Phase);
    }

    [Fact]
    public void ConfirmationGate_FoldedSeatsMustStillConfirm()
    {
        (PokerRound round, _, _, _) = StartBetting(betLimit: 10, firstActor: 0, 100, 100, 100);
        round.TryAction(0, PokerActionType.Bet, 5);
        round.TryAction(1, PokerActionType.Fold);
        round.TryAction(2, PokerActionType.Call);
        Assert.Equal(PokerPhase.AwaitingConfirmation, round.Phase);

        round.Confirm(0);
        round.Confirm(2);
        Assert.Equal(PokerPhase.AwaitingConfirmation, round.Phase);   // folded seat 1 still owes an ack
        round.Confirm(1);

        Assert.Equal(PokerPhase.Complete, round.Phase);
    }

    [Fact]
    public void ForceConfirmTimeout_CompletesTheGateRegardless()
    {
        PokerRound round = ReachGate(100, 100, 100);

        round.ForceConfirmTimeout();

        Assert.Equal(PokerPhase.Complete, round.Phase);
    }

    [Fact]
    public void ReevaluateAfterAbandon_WhenCurrentActorAbandons_FoldsThemAndAdvancesAction()
    {
        (PokerRound round, Deal deal, _, _) = StartBetting(betLimit: 10, firstActor: 0, 100, 100, 100);
        round.TryAction(0, PokerActionType.Bet, 5);
        Assert.Equal(1, round.CurrentActorIndex);

        ClearHand(deal, 1);
        round.ReevaluateAfterAbandon();

        Assert.True(round.HasFolded(1));
        Assert.Equal(2, round.CurrentActorIndex);
        Assert.Equal(PokerPhase.Betting, round.Phase);
    }

    [Fact]
    public void ReevaluateAfterAbandon_DuringSelection_WithTwoLeft_BeginsBetting()
    {
        (Deal deal, _, ChipPools pools) = CreateContext(100, 100, 100);
        PokerRound round = new PokerRound(deal, pools.Pot, 0, 10);
        SelectFor(round, deal, 0, "2c 3c 4c 5c 6c");
        SelectFor(round, deal, 1, "2d 3d 4d 5d 6d");
        Assert.Equal(PokerPhase.SelectingCards, round.Phase);   // seat 2 has not selected

        ClearHand(deal, 2);
        round.ReevaluateAfterAbandon();

        Assert.Equal(PokerPhase.Betting, round.Phase);
        Assert.True(round.HasFolded(2));
        Assert.Equal(0, round.CurrentActorIndex);
    }

    [Fact]
    public void ReevaluateAfterAbandon_DuringSelection_LeavingOneContender_CompletesUncontested()
    {
        (Deal deal, _, ChipPools pools) = CreateContext(100, 100);
        PokerRound round = new PokerRound(deal, pools.Pot, 0, 10);
        SelectFor(round, deal, 0, "2c 3c 4c 5c 6c");

        ClearHand(deal, 1);
        round.ReevaluateAfterAbandon();

        Assert.Equal(PokerPhase.Complete, round.Phase);
        Assert.Equal(0, round.WinnerIndex);
    }

    [Fact]
    public void IsComplete_TracksTheCompletePhase()
    {
        (PokerRound round, _, _, _) = StartBetting(betLimit: 10, firstActor: 0, 100, 100);
        Assert.False(round.IsComplete);

        round.TryAction(0, PokerActionType.Bet, 5);
        round.TryAction(1, PokerActionType.Fold);

        Assert.True(round.IsComplete);
    }

    [Fact]
    public void LegalActions_WithNoBetYet_OffersCheckBetFoldForTheCurrentActor()
    {
        (PokerRound round, _, _, _) = StartBetting(betLimit: 10, firstActor: 0, 100, 100);

        IReadOnlyList<PokerActionType> actions = round.LegalActions(0);

        Assert.Contains(PokerActionType.Check, actions);
        Assert.Contains(PokerActionType.Bet, actions);
        Assert.Contains(PokerActionType.Fold, actions);
        Assert.DoesNotContain(PokerActionType.Call, actions);
        Assert.DoesNotContain(PokerActionType.Raise, actions);
    }

    [Fact]
    public void LegalActions_FacingACoverableBet_OffersCallRaiseFold()
    {
        (PokerRound round, _, _, _) = StartBetting(betLimit: 10, firstActor: 0, 100, 100);
        round.TryAction(0, PokerActionType.Bet, 5);

        IReadOnlyList<PokerActionType> actions = round.LegalActions(1);

        Assert.Contains(PokerActionType.Call, actions);
        Assert.Contains(PokerActionType.Raise, actions);
        Assert.Contains(PokerActionType.Fold, actions);
        Assert.DoesNotContain(PokerActionType.Check, actions);
    }

    [Fact]
    public void LegalActions_WhenTheShortStackCannotCoverTheBet_IsFoldOnly()
    {
        (PokerRound round, _, _, _) = StartBetting(betLimit: 10, firstActor: 0, 100, 3);
        round.TryAction(0, PokerActionType.Bet, 5);

        Assert.Equal([PokerActionType.Fold], round.LegalActions(1));
    }

    [Fact]
    public void LegalActions_ForASeatThatIsNotTheCurrentActor_IsEmpty()
    {
        (PokerRound round, _, _, _) = StartBetting(betLimit: 10, firstActor: 0, 100, 100);

        Assert.Empty(round.LegalActions(1));
    }

    private static PokerRound ReachGate(params int[] chipsPerSeat)
    {
        (PokerRound round, _, _, _) = StartBetting(10, 0, chipsPerSeat);
        for (int seat = 0; seat < chipsPerSeat.Length; seat++)
            round.TryAction(round.CurrentActorIndex, PokerActionType.Check);
        Assert.Equal(PokerPhase.AwaitingConfirmation, round.Phase);
        return round;
    }

    private static (PokerRound round, Deal deal, Player[] players, ChipPools pools) StartBetting(
        int betLimit, int firstActor, params int[] chipsPerSeat)
    {
        (Deal deal, Player[] players, ChipPools pools) = CreateContext(chipsPerSeat);
        PokerRound round = new PokerRound(deal, pools.Pot, firstActor, betLimit);

        string[] suits = ["c", "d", "h", "s"];
        for (int seat = 0; seat < chipsPerSeat.Length; seat++)
            SelectFor(round, deal, seat, $"2{suits[seat]} 3{suits[seat]} 4{suits[seat]} 5{suits[seat]} 6{suits[seat]}");

        Assert.Equal(PokerPhase.Betting, round.Phase);
        return (round, deal, players, pools);
    }

    private static void SelectFor(PokerRound round, Deal deal, int seat, string cards)
    {
        IReadOnlyList<Card> five = Parse(cards);
        foreach (Card card in five) deal.Seats[seat].Hand.AddCard(card);
        Assert.True(round.TrySelectCards(seat, five));
    }

    private static void ClearHand(Deal deal, int seat)
    {
        Hand hand = deal.Seats[seat].Hand;
        foreach (Card card in hand.Cards.ToList()) hand.TryRemoveCard(card);
    }

    private static (Deal deal, Player[] players, ChipPools pools) CreateContext(params int[] chipsPerSeat)
    {
        Player[] players = [.. chipsPerSeat.Select((chips, index) => new Player(chips, $"P{index}"))];
        Deal deal = Deal.Create(new Deck(), players);

        foreach (Hand hand in deal.Seats.Select(seat => seat.Hand).Append(deal.Widow))
            foreach (Card card in hand.Cards.ToList())
                hand.TryRemoveCard(card);

        return (deal, players, new ChipPools());
    }

    private static IReadOnlyList<Card> Parse(string cards) =>
        [.. cards.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(ParseCard)];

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
