namespace Tripoley.Engine;

public enum GamePhase
{
    WaitingForDeal,
    AwaitingAntes,
    DealComplete,
    HeartsInProgress,
    PokerInProgress,
    MichiganRummyInProgress,
    MichiganComplete,
    GameComplete
}

public class Game
{
    private readonly Dictionary<Guid, Player> _players;
    private readonly List<Guid> _seatOrder;
    private readonly HashSet<Guid> _abandoned = [];
    private HashSet<Guid> _antesOwed = [];
    private readonly Random _random;
    private Guid _dealerId;
    public Deal? CurrentDeal { get; private set; }
    public int DealNumber { get; private set; }
    public GamePhase GamePhase  { get; private set; } = GamePhase.WaitingForDeal;
    public ChipPools Pools { get; }
    public IReadOnlyList<HeartsAward>? CurrentHeartsAwards { get; private set; }
    public const int MinPlayerCount = 2;
    public const int MaxPlayerCount = 9;
    public const int StartingChips = 100;
    public const int DefaultBetLimit = 10;
    public const int DefaultAnteAmount = 1;
    public MichiganRound? CurrentMichiganRound { get; private set; }
    public PokerRound? CurrentPokerRound { get; private set; }
    public IReadOnlyList<PokerAward>? CurrentPokerAwards { get; private set; }
    public MichiganSettlement? CurrentMichiganSettlement { get; private set; }
    private readonly int _betLimit;
    private readonly List<GameOutcome> _outcomes = [];
    public Game(IEnumerable<Player> players, Random? random = null, int betLimit = DefaultBetLimit,
        int anteAmount = DefaultAnteAmount)
    {
        ArgumentNullException.ThrowIfNull(players);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(betLimit);

        _random = random ?? Random.Shared;
        _betLimit = betLimit;
        Pools = new ChipPools(anteAmount);
        _players = new Dictionary<Guid, Player>();
        _seatOrder = new List<Guid>();

        foreach (Player player in players)
        {
            if (player is null) throw new ArgumentException("Players must not contain null entries.", nameof(players));
            if (!_players.TryAdd(player.Id, player)) throw new ArgumentException($"Duplicate player ID: {player.Id}.", nameof(players));
            
            _players[player.Id] = player;
            _seatOrder.Add(player.Id);
        }

        if (_players.Count < MinPlayerCount || _players.Count > MaxPlayerCount) throw new ArgumentException($"Player count must be between {MinPlayerCount} and {MaxPlayerCount}.", nameof(players));
    }
    public void StartNewDeal()
    {
        if (GamePhase != GamePhase.WaitingForDeal) return;
        DealToEligiblePlayers();
    }

    public void OpenAnteGate(IReadOnlySet<Guid>? refillable = null)
    {
        if (GamePhase != GamePhase.WaitingForDeal) return;

        var owing = _seatOrder
            .Select(id => _players[id])
            .Where(p => !_abandoned.Contains(p.Id)
                && (p.ChipCount >= Pools.AnteCost || refillable?.Contains(p.Id) == true))
            .ToList();
        if (owing.Count < MinPlayerCount)
        {
            GamePhase = GamePhase.GameComplete;
            CurrentDeal = null;
            return;
        }

        _antesOwed = owing.Select(player => player.Id).ToHashSet();
        GamePhase = GamePhase.AwaitingAntes;
    }

    public bool OwesAnte(Guid playerId) =>
        GamePhase == GamePhase.AwaitingAntes && _antesOwed.Contains(playerId);

    public bool TryAnte(Guid playerId)
    {
        if (GamePhase != GamePhase.AwaitingAntes) return false;
        if (!_antesOwed.Contains(playerId)) return false;
        if (_players[playerId].ChipCount < Pools.AnteCost) return false;

        _antesOwed.Remove(playerId);
        if (_antesOwed.Count == 0) DealToEligiblePlayers();
        return true;
    }

    private List<Player> EligiblePlayers() =>
        _seatOrder
            .Select(id => _players[id])
            .Where(p => p.ChipCount >= Pools.AnteCost && !_abandoned.Contains(p.Id))
            .ToList();

    private void DealToEligiblePlayers()
    {
        var eligible = EligiblePlayers();
        if (eligible.Count < MinPlayerCount)
        {
            GamePhase = GamePhase.GameComplete;
            CurrentDeal = null;
            return;
        }

        _dealerId = _dealerId == Guid.Empty
            ? eligible[0].Id
            : NextEligibleDealer(_dealerId, eligible);

        foreach (Player player in eligible) Pools.AddAnte(player);

        var deck = new Deck(_random);
        deck.Shuffle();

        CurrentDeal = Deal.Create(deck, eligible);
        DealNumber++;
        CurrentPokerRound = null;
        CurrentPokerAwards = null;
        CurrentMichiganSettlement = null;
        GamePhase = GamePhase.DealComplete;
    }
    public void StartHeartsPhase()
    {
        if (CurrentDeal == null || GamePhase != GamePhase.DealComplete) throw new InvalidOperationException("Cannot start the Hearts phase before the deal is complete.");

        GamePhase = GamePhase.HeartsInProgress;
        CurrentHeartsAwards = HeartsEvaluator.Settle(CurrentDeal, Pools);
        _outcomes.Add(new HeartsSettled(CurrentHeartsAwards));
    }

    public IReadOnlyList<GameOutcome> DrainOutcomes()
    {
        GameOutcome[] drained = [.. _outcomes];
        _outcomes.Clear();
        return drained;
    }
    public void StartPokerPhase()
    {
        if (CurrentDeal == null || GamePhase != GamePhase.HeartsInProgress) throw new InvalidOperationException("Cannot start the Poker phase before the Hearts phase.");

        int firstActor = FindLeaderPosition(_dealerId, CurrentDeal.Seats);
        CurrentPokerRound = new PokerRound(CurrentDeal, Pools.Pot, firstActor, _betLimit);
        CurrentPokerAwards = null;
        GamePhase = GamePhase.PokerInProgress;
    }

    public bool TrySelectPokerCards(int seatIndex, IReadOnlyList<Card> five)
    {
        if (CurrentPokerRound is not { } round || GamePhase != GamePhase.PokerInProgress) return false;

        PokerPhase phaseBefore = round.Phase;
        bool selected = round.TrySelectCards(seatIndex, five);
        if (selected) OnPokerProgress(phaseBefore);
        return selected;
    }

    public bool TryPokerAction(int seatIndex, PokerActionType action, int amount = 0)
    {
        if (CurrentPokerRound is not { } round || GamePhase != GamePhase.PokerInProgress) return false;

        PokerPhase phaseBefore = round.Phase;
        bool acted = round.TryAction(seatIndex, action, amount);
        if (acted) OnPokerProgress(phaseBefore);
        return acted;
    }

    public void ConfirmPokerResult(int seatIndex)
    {
        if (CurrentPokerRound is not { } round || GamePhase != GamePhase.PokerInProgress) return;

        PokerPhase phaseBefore = round.Phase;
        round.Confirm(seatIndex);
        OnPokerProgress(phaseBefore);
    }

    public void GhostConfirmPokerResult(int seatIndex)
    {
        if (CurrentPokerRound is not { } round || GamePhase != GamePhase.PokerInProgress) return;

        PokerPhase phaseBefore = round.Phase;
        round.GhostConfirm(seatIndex);
        OnPokerProgress(phaseBefore);
    }

    public void ForcePokerConfirmTimeout()
    {
        if (CurrentPokerRound is not { } round || GamePhase != GamePhase.PokerInProgress) return;

        PokerPhase phaseBefore = round.Phase;
        round.ForceConfirmTimeout();
        OnPokerProgress(phaseBefore);
    }

    private void OnPokerProgress(PokerPhase phaseBefore)
    {
        PokerRound round = CurrentPokerRound!;

        bool bettingJustResolved =
            phaseBefore is PokerPhase.SelectingCards or PokerPhase.Betting &&
            round.Phase is PokerPhase.AwaitingConfirmation or PokerPhase.Complete;
        if (bettingJustResolved) SettlePokerRound();

        if (round.Phase == PokerPhase.Complete) StartMichiganRound(round.WinnerIndex!.Value);
    }

    private void SettlePokerRound()
    {
        PokerRound round = CurrentPokerRound!;
        int[] dealtIn = [.. Enumerable.Range(0, CurrentDeal!.Seats.Count)];

        if (round.ContenderCount == 1)
        {
            int winnerSeat = round.WinnerIndex!.Value;
            int potChips = Pools.Pot.ChipCount;
            Pools.Pot.Award(CurrentDeal.Seats[winnerSeat].Player, potChips);
            _outcomes.Add(new PokerRoundResolved(dealtIn, [new PokerSeatResult(winnerSeat, potChips, null, 0)]));
            return;
        }

        IReadOnlyDictionary<int, PokerHandRank> contenders = round.Contenders();
        PotDistribution distribution = PotDistributor.Distribute(Pools.Pot.ChipCount, contenders);
        var awards = new List<PokerAward>();
        var winners = new List<PokerSeatResult>();
        foreach (int seatIndex in contenders.Keys)
        {
            int chips = distribution.Payouts.GetValueOrDefault(seatIndex);
            if (chips > 0)
            {
                Pools.Pot.Award(CurrentDeal.Seats[seatIndex].Player, chips);
                PokerHandRank rank = contenders[seatIndex];
                int beaten = contenders.Values.Count(other => other.CompareTo(rank) < 0);
                winners.Add(new PokerSeatResult(seatIndex, chips, rank.Category, beaten));
            }
            awards.Add(new PokerAward(seatIndex, chips, round.SelectedCards(seatIndex)!));
        }
        CurrentPokerAwards = awards;
        _outcomes.Add(new PokerRoundResolved(dealtIn, winners));
    }

    public void StartMichiganRound()
    {
        StartMichiganRound(FindLeaderPosition(_dealerId, CurrentDeal!.Seats));
    }
    public void StartMichiganRound(int firstLeaderIndex)
    {
        if (CurrentDeal == null || GamePhase != GamePhase.PokerInProgress) throw new InvalidOperationException("Cannot start the Michigan round before the Poker phase.");

        CurrentMichiganRound = new MichiganRound(CurrentDeal, firstLeaderIndex);
        GamePhase = GamePhase.MichiganRummyInProgress;
    }

    public void SettleMichiganRound()
    {
        var payments = new List<MichiganPayment>();

        if (CurrentMichiganRound!.WinnerIndex is int winnerIndex)
        {
            var winner = CurrentDeal!.Seats[winnerIndex].Player;

            int kittyChips = Pools.Get(ChipPoolType.Kitty).ChipCount;
            Pools.ClaimChips(ChipPoolType.Kitty, winner);
            _outcomes.Add(new MichiganRoundWon(winnerIndex));

            for (int i = 0; i < CurrentDeal.Seats.Count; i ++)
            {
                if (i == winnerIndex) continue;

                Player player = CurrentDeal.Seats[i].Player;
                int remainingCards = CurrentDeal.Seats[i].Hand.CardsRemaining;

                int paid = CollectPerCard(player, remainingCards, winner.AddChips);
                if (paid > 0) payments.Add(new MichiganPayment(i, paid));
            }

            CurrentMichiganSettlement = new MichiganSettlement(winnerIndex, kittyChips, payments);
        }
        else
        {
            ChipPool kitty = Pools.Get(ChipPoolType.Kitty);
            int kittyBefore = kitty.ChipCount;
            for (int i = 0; i < CurrentDeal!.Seats.Count; i++)
            {
                Seat seat = CurrentDeal.Seats[i];
                int paid = CollectPerCard(seat.Player, seat.Hand.CardsRemaining, kitty.AddChips);
                if (paid > 0) payments.Add(new MichiganPayment(i, paid));
            }

            CurrentMichiganSettlement = new MichiganSettlement(null, kitty.ChipCount - kittyBefore, payments);
        }
    }

    public void EndMichiganSummary()
    {
        if (GamePhase == GamePhase.MichiganComplete) GamePhase = GamePhase.WaitingForDeal;
    }

    public bool TryPlayCard(int playerIndex, Card card)
    {
        if (CurrentMichiganRound == null || GamePhase != GamePhase.MichiganRummyInProgress) return false;

        bool played = CurrentMichiganRound.TryPlay(playerIndex, card);
        
        if (played && CurrentMichiganRound.Phase == RoundPhase.RoundComplete)
        {
            SettleMichiganRound();
            GamePhase = GamePhase.MichiganComplete;
        }
        return played;
    }

    public bool IsAbandoned(Guid playerId) => _abandoned.Contains(playerId);

    public void Abandon(Guid playerId, bool forfeitChips = true)
    {
        if (GamePhase == GamePhase.GameComplete) return;

        _abandoned.Add(playerId);
        DiscardHandToWidow(playerId);
        if (forfeitChips) ForfeitChipsToPools(playerId);

        GamePhase phaseBeforeReevaluation = GamePhase;
        PokerPhase? pokerPhaseBefore = CurrentPokerRound?.Phase;
        ActiveRound?.ReevaluateAfterAbandon();

        var remaining = RemainingPlayers();
        if (remaining.Count <= 1)
        {
            CompleteGame(remaining.Count == 1 ? remaining[0] : null);
            return;
        }

        if (phaseBeforeReevaluation == GamePhase.MichiganRummyInProgress && CurrentMichiganRound!.IsComplete)
        {
            SettleMichiganRound();
            GamePhase = GamePhase.MichiganComplete;
        }
        else if (phaseBeforeReevaluation == GamePhase.PokerInProgress)
        {
            OnPokerProgress(pokerPhaseBefore!.Value);
        }
        else if (phaseBeforeReevaluation == GamePhase.AwaitingAntes)
        {
            _antesOwed.Remove(playerId);
            if (_antesOwed.Count == 0) DealToEligiblePlayers();
        }
    }

    private IInteractiveRound? ActiveRound => GamePhase switch
    {
        GamePhase.MichiganRummyInProgress => CurrentMichiganRound,
        GamePhase.PokerInProgress => CurrentPokerRound,
        _ => null
    };

    // Today the sole remaining player takes the layout. When the Poker phase exists this is where the
    // final showdown awards the leftover pools instead; keep the sweep behind AwardAllPoolsTo either way.
    private void CompleteGame(Player? winner)
    {
        if (winner is not null) AwardAllPoolsTo(winner);
        GamePhase = GamePhase.GameComplete;
    }

    public void AwardAllPoolsTo(Player player)
    {
        ArgumentNullException.ThrowIfNull(player);
        Pools.ClaimAll(player);
    }

    private List<Player> RemainingPlayers() =>
        _seatOrder.Select(id => _players[id]).Where(p => !_abandoned.Contains(p.Id)).ToList();

    private void ForfeitChipsToPools(Guid playerId)
    {
        Player player = _players[playerId];
        int chips = player.ChipCount;
        if (chips <= 0) return;

        player.TryRemoveChips(chips);
        Pools.Scatter(chips);
    }

    private void DiscardHandToWidow(Guid playerId)
    {
        if (CurrentDeal is not { } deal) return;

        Seat? seat = deal.Seats.FirstOrDefault(s => s.Player.Id == playerId);
        if (seat is null) return;

        foreach (Card card in seat.Hand.Cards.ToList())
        {
            seat.Hand.TryRemoveCard(card);
            deal.Widow.AddCard(card);
        }
    }

    private static int CollectPerCard(Player payer, int cardCount, Action<int> deposit)
    {
        int payment = Math.Min(cardCount, payer.ChipCount);
        payer.TryRemoveChips(payment);
        deposit(payment);
        return payment;
    }

    private Guid NextEligibleDealer(Guid currentDealerId, IReadOnlyList<Player> eligible)
    {
        var eligibleIds = eligible.Select(p => p.Id).ToHashSet();
        int start = _seatOrder.IndexOf(currentDealerId);

        for (int offset = 1; offset <= _seatOrder.Count; offset++)
        {
            Guid candidate = _seatOrder[(start + offset) % _seatOrder.Count];
            if (eligibleIds.Contains(candidate)) return candidate;
        }
        throw new InvalidOperationException("No eligible leader found.");
    }

    private static int FindLeaderPosition(Guid dealerId, IReadOnlyList<Seat> seats)
    {
        if (dealerId == Guid.Empty) throw new InvalidOperationException("Dealer not set.");
        
        for (int index = 0; index < seats.Count; index++)
        {
            if (seats[index].Player.Id == dealerId)
                return (index + 1) % seats.Count;
        }
        throw new InvalidOperationException("No eligible leader found.");
    }
}