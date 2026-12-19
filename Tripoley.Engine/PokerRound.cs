namespace Tripoley.Engine;

public enum PokerPhase
{
    SelectingCards,
    Betting,
    AwaitingConfirmation,
    Complete
}

public enum PokerActionType
{
    Check,
    Bet,
    Call,
    Raise,
    Fold
}

public class PokerRound : IInteractiveRound
{
    private const int PokerHandSize = 5;

    private readonly IReadOnlyList<Hand> _hands;
    private readonly IReadOnlyList<Player> _players;
    private readonly Pot _pot;
    private readonly int _firstActorIndex;
    private readonly int _seatCount;

    private readonly List<Card>?[] _selected;
    private readonly bool[] _folded;
    private readonly bool[] _actedSinceAggression;
    private readonly bool[] _confirmed;
    private readonly bool[] _ghostConfirmed;

    public PokerPhase Phase { get; private set; } = PokerPhase.SelectingCards;
    public int CurrentActorIndex { get; private set; }
    public int BetLimit { get; }
    public int? WinnerIndex { get; private set; }

    public bool IsComplete => Phase == PokerPhase.Complete;

    public PokerRound(Deal deal, Pot pot, int firstActorIndex, int betLimit)
    {
        ArgumentNullException.ThrowIfNull(deal);
        ArgumentNullException.ThrowIfNull(pot);
        if (firstActorIndex < 0 || firstActorIndex >= deal.Seats.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(firstActorIndex));
        }
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(betLimit);

        _seatCount = deal.Seats.Count;
        _hands = [.. deal.Seats.Select(seat => seat.Hand)];
        _players = [.. deal.Seats.Select(seat => seat.Player)];
        _pot = pot;
        _firstActorIndex = firstActorIndex;
        BetLimit = betLimit;

        _selected = new List<Card>?[_seatCount];
        _folded = new bool[_seatCount];
        _actedSinceAggression = new bool[_seatCount];
        _confirmed = new bool[_seatCount];
        _ghostConfirmed = new bool[_seatCount];
        CurrentActorIndex = firstActorIndex;
    }

    public bool HasFolded(int seatIndex)
    {
        ValidateSeat(seatIndex);
        return _folded[seatIndex];
    }

    public IReadOnlyList<Card>? SelectedCards(int seatIndex)
    {
        ValidateSeat(seatIndex);
        return _selected[seatIndex];
    }

    public int ContenderCount => ContenderSeats().Count;

    public IReadOnlyDictionary<int, PokerHandRank> Contenders() =>
        ContenderSeats().ToDictionary(seat => seat, seat => PokerEvaluator.Evaluate(_selected[seat]!));

    public bool TrySelectCards(int seatIndex, IReadOnlyList<Card> five)
    {
        if (Phase != PokerPhase.SelectingCards) return false;
        ValidateSeat(seatIndex);
        if (IsAbandoned(seatIndex) || _selected[seatIndex] is not null) return false;
        if (five is null || five.Count != PokerHandSize || five.Distinct().Count() != PokerHandSize) return false;

        Hand hand = _hands[seatIndex];
        if (!five.All(hand.Contains)) return false;

        _selected[seatIndex] = [.. five];
        if (AllContendersSelected()) BeginBetting();
        return true;
    }

    public bool TryAction(int seatIndex, PokerActionType action, int amount = 0)
    {
        if (Phase != PokerPhase.Betting) return false;
        ValidateSeat(seatIndex);
        if (seatIndex != CurrentActorIndex || _folded[seatIndex]) return false;

        return action switch
        {
            PokerActionType.Check => TryCheck(seatIndex, amount),
            PokerActionType.Bet => TryBet(seatIndex, amount),
            PokerActionType.Call => TryCall(seatIndex, amount),
            PokerActionType.Raise => TryRaise(seatIndex, amount),
            PokerActionType.Fold => Fold(seatIndex),
            _ => false,
        };
    }

    public IReadOnlyList<PokerActionType> LegalActions(int seatIndex)
    {
        ValidateSeat(seatIndex);
        if (Phase != PokerPhase.Betting || seatIndex != CurrentActorIndex || _folded[seatIndex])
        {
            return [];
        }

        int chips = _players[seatIndex].ChipCount;
        int toCall = _pot.AmountToCall(seatIndex);

        var actions = new List<PokerActionType> { PokerActionType.Fold };
        if (toCall == 0) actions.Add(PokerActionType.Check);
        if (_pot.CurrentBet == 0 && chips >= 1) actions.Add(PokerActionType.Bet);
        if (toCall > 0 && chips >= toCall) actions.Add(PokerActionType.Call);
        if (_pot.CurrentBet > 0 && chips >= toCall + 1) actions.Add(PokerActionType.Raise);
        return actions;
    }

    public void Confirm(int seatIndex) => RecordConfirmation(seatIndex, _confirmed);

    public void GhostConfirm(int seatIndex) => RecordConfirmation(seatIndex, _ghostConfirmed);

    public bool AllConfirmed =>
        Enumerable.Range(0, _seatCount)
            .Where(seat => !IsAbandoned(seat))
            .All(seat => _confirmed[seat] || _ghostConfirmed[seat]);

    public void ForceConfirmTimeout()
    {
        if (Phase == PokerPhase.AwaitingConfirmation) Phase = PokerPhase.Complete;
    }

    public void ReevaluateAfterAbandon()
    {
        for (int seat = 0; seat < _seatCount; seat++)
        {
            if (IsAbandoned(seat)) _folded[seat] = true;
        }

        switch (Phase)
        {
            case PokerPhase.SelectingCards:
                if (ContenderSeats().Count <= 1) CompleteUncontested();
                else if (AllContendersSelected()) BeginBetting();
                break;
            case PokerPhase.Betting:
                ReevaluateBetting();
                break;
            case PokerPhase.AwaitingConfirmation:
                CompleteIfAllConfirmed();
                break;
        }
    }

    private bool TryCheck(int seatIndex, int amount)
    {
        if (amount != 0 || _pot.AmountToCall(seatIndex) != 0) return false;

        _actedSinceAggression[seatIndex] = true;
        AdvanceOrClose();
        return true;
    }

    private bool TryBet(int seatIndex, int amount)
    {
        if (_pot.CurrentBet != 0 || amount < 1 || amount > BetLimit) return false;
        if (_players[seatIndex].ChipCount < amount) return false;

        _pot.Commit(_players[seatIndex], seatIndex, amount);
        MakeAggressor(seatIndex);
        AdvanceOrClose();
        return true;
    }

    private bool TryCall(int seatIndex, int amount)
    {
        int toCall = _pot.AmountToCall(seatIndex);
        if (amount != 0 || toCall <= 0 || _players[seatIndex].ChipCount < toCall) return false;

        _pot.Commit(_players[seatIndex], seatIndex, toCall);
        _actedSinceAggression[seatIndex] = true;
        AdvanceOrClose();
        return true;
    }

    private bool TryRaise(int seatIndex, int amount)
    {
        if (_pot.CurrentBet <= 0 || amount < 1 || amount > BetLimit) return false;

        int total = _pot.AmountToCall(seatIndex) + amount;
        if (_players[seatIndex].ChipCount < total) return false;

        _pot.Commit(_players[seatIndex], seatIndex, total);
        MakeAggressor(seatIndex);
        AdvanceOrClose();
        return true;
    }

    private bool Fold(int seatIndex)
    {
        _folded[seatIndex] = true;
        _actedSinceAggression[seatIndex] = true;
        AdvanceOrClose();
        return true;
    }

    private void MakeAggressor(int seatIndex)
    {
        Array.Clear(_actedSinceAggression);
        _actedSinceAggression[seatIndex] = true;
    }

    private void AdvanceOrClose()
    {
        if (ContenderSeats().Count <= 1)
        {
            CompleteUncontested();
            return;
        }
        if (BettingClosed())
        {
            CloseBettingToShowdown();
            return;
        }
        CurrentActorIndex = NextActor(CurrentActorIndex);
    }

    private void ReevaluateBetting()
    {
        if (ContenderSeats().Count <= 1)
        {
            CompleteUncontested();
            return;
        }
        if (_folded[CurrentActorIndex]) CurrentActorIndex = NextActor(CurrentActorIndex);
        if (BettingClosed()) CloseBettingToShowdown();
    }

    private void BeginBetting()
    {
        Phase = PokerPhase.Betting;
        Array.Clear(_actedSinceAggression);
        CurrentActorIndex = _folded[_firstActorIndex] ? NextActor(_firstActorIndex) : _firstActorIndex;
    }

    private void CompleteUncontested()
    {
        WinnerIndex = ContenderSeats().Single();
        Phase = PokerPhase.Complete;
    }

    private void CloseBettingToShowdown()
    {
        WinnerIndex = DetermineWinner();
        Phase = PokerPhase.AwaitingConfirmation;
    }

    private int DetermineWinner()
    {
        PokerHandRank? best = null;
        int bestSeat = -1;
        for (int offset = 0; offset < _seatCount; offset++)
        {
            int seat = (_firstActorIndex + offset) % _seatCount;
            if (_folded[seat]) continue;

            PokerHandRank rank = PokerEvaluator.Evaluate(_selected[seat]!);
            if (best is null || rank.CompareTo(best) > 0)
            {
                best = rank;
                bestSeat = seat;
            }
        }
        return bestSeat;
    }

    private void RecordConfirmation(int seatIndex, bool[] flags)
    {
        if (Phase != PokerPhase.AwaitingConfirmation) return;
        ValidateSeat(seatIndex);
        if (IsAbandoned(seatIndex)) return;

        flags[seatIndex] = true;
        CompleteIfAllConfirmed();
    }

    private void CompleteIfAllConfirmed()
    {
        if (AllConfirmed) Phase = PokerPhase.Complete;
    }

    private bool AllContendersSelected() => ContenderSeats().All(seat => _selected[seat] is not null);

    private bool BettingClosed() => ContenderSeats().All(seat => _actedSinceAggression[seat]);

    private List<int> ContenderSeats() =>
        [.. Enumerable.Range(0, _seatCount).Where(seat => !_folded[seat])];

    private int NextActor(int from)
    {
        for (int offset = 1; offset <= _seatCount; offset++)
        {
            int candidate = (from + offset) % _seatCount;
            if (!_folded[candidate]) return candidate;
        }
        return from;
    }

    private bool IsAbandoned(int seatIndex) => _hands[seatIndex].CardsRemaining == 0;

    private void ValidateSeat(int seatIndex)
    {
        if (seatIndex < 0 || seatIndex >= _seatCount)
        {
            throw new ArgumentOutOfRangeException(nameof(seatIndex));
        }
    }
}
