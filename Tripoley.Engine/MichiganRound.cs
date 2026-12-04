namespace Tripoley.Engine;

public enum RoundPhase
{
    // AwaitingOpeningLead = No card has been played yet
    AwaitingOpeningLead,
    // RunInProgress = The next legal card may be played
    RunInProgress,
    // RunStopped = The current player may lead a new suit if they have one
    RunStopped,
    // RoundComplete = Play is over, can happen with or without a winner
    RoundComplete
}

public class MichiganRound : IInteractiveRound
{
    private readonly Deal _deal;
    private readonly IReadOnlyList<Hand> _hands;

    public int CurrentLeaderIndex { get; private set; }
    public Card? LastPlayedCard { get; private set; }
    public int? LastPlayerIndex { get; private set; }
    public int? WinnerIndex { get; private set; }
    public RoundPhase Phase { get; private set; } = RoundPhase.AwaitingOpeningLead;
    public bool IsComplete => Phase == RoundPhase.RoundComplete;

    public MichiganRound(Deal deal, int firstLeaderIndex)
    {
        ArgumentNullException.ThrowIfNull(deal);

        if (firstLeaderIndex < 0 || firstLeaderIndex >= deal.Seats.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(firstLeaderIndex));
        }
        _deal = deal;
        _hands = [.. deal.Seats.Select(s => s.Hand)];
        CurrentLeaderIndex = firstLeaderIndex;
    }
    private void ValidatePlayerIndex(int playerIndex)
{
    if (playerIndex < 0 || playerIndex >= _deal.Seats.Count)
    {
        throw new ArgumentOutOfRangeException(nameof(playerIndex));
    }
}
    private void AdvanceAfterPlay(int playerIndex, Card playedCard)
    {
        LastPlayedCard = playedCard;
        LastPlayerIndex = playerIndex;
        if (CompleteIfHandEmpty(playerIndex))
        {
            return;
        }
        HandleRunStop(playerIndex, playedCard);
    }
    private void HandleRunStop(int playerIndex, Card lastPlayedCard)
    {
        if (RunEngine.IsRunStopped(lastPlayedCard, _hands))
        {
            if (RunEngine.CanLeadAfterStop(_hands[playerIndex], lastPlayedCard.Suit))
            {
                CurrentLeaderIndex = playerIndex;
                Phase = RoundPhase.RunStopped;
            }
            else if (RunEngine.FindNextLeaderIndex(_hands, playerIndex, lastPlayedCard.Suit, out int nextLeaderIndex))
            {
                CurrentLeaderIndex = nextLeaderIndex;
                Phase = RoundPhase.RunStopped;
            }
            else
            {
                Phase = RoundPhase.RoundComplete;
            }
        }
        else
        {
            Phase = RoundPhase.RunInProgress;
        }
    }

    public void ReevaluateAfterAbandon()
    {
        switch (Phase)
        {
            case RoundPhase.AwaitingOpeningLead:
                ReseatOpeningLeaderIfNeeded();
                break;
            case RoundPhase.RunInProgress:
                ReevaluateRunInProgress();
                break;
            case RoundPhase.RunStopped:
                ReseatStoppedLeaderIfNeeded();
                break;
        }
    }
    private void ReseatOpeningLeaderIfNeeded()
    {
        if (HasCards(CurrentLeaderIndex))
        {
            return;
        }
        if (FindSeatFrom(CurrentLeaderIndex, HasCards, out int nextLeaderIndex))
        {
            CurrentLeaderIndex = nextLeaderIndex;
        }
        else
        {
            Phase = RoundPhase.RoundComplete;
        }
    }
    private void ReevaluateRunInProgress()
    {
        if (LastPlayedCard is not { } lastCard || !RunEngine.IsRunStopped(lastCard, _hands))
        {
            return;
        }
        PassLeadAfterStop(LastPlayerIndex ?? CurrentLeaderIndex, lastCard.Suit);
    }
    private void ReseatStoppedLeaderIfNeeded()
    {
        if (LastPlayedCard is not { } lastCard)
        {
            return;
        }
        if (RunEngine.CanLeadAfterStop(_hands[CurrentLeaderIndex], lastCard.Suit))
        {
            return;
        }
        PassLeadAfterStop(CurrentLeaderIndex, lastCard.Suit);
    }
    private void PassLeadAfterStop(int fromIndex, Suit previousSuit)
    {
        if (FindSeatFrom(fromIndex, index => RunEngine.CanLeadAfterStop(_hands[index], previousSuit), out int nextLeaderIndex))
        {
            CurrentLeaderIndex = nextLeaderIndex;
            Phase = RoundPhase.RunStopped;
        }
        else
        {
            Phase = RoundPhase.RoundComplete;
        }
    }
    private bool HasCards(int seatIndex) => _hands[seatIndex].CardsRemaining > 0;
    private bool FindSeatFrom(int startIndex, Func<int, bool> canLead, out int seatIndex)
    {
        for (int offset = 0; offset < _hands.Count; offset++)
        {
            int candidate = (startIndex + offset) % _hands.Count;
            if (canLead(candidate))
            {
                seatIndex = candidate;
                return true;
            }
        }
        seatIndex = default;
        return false;
    }
    private bool CompleteIfHandEmpty(int playerIndex)
    {
        Hand hand = _hands[playerIndex];
        if (hand.CardsRemaining <= 0)
        {
            Phase = RoundPhase.RoundComplete;
            WinnerIndex = playerIndex;
            return true;
        }
        return false;
    }
    private bool TryLeadOpeningCard(int playerIndex, Card cardToLead)
    {
        Hand hand = _hands[playerIndex];

        if (
            playerIndex != CurrentLeaderIndex ||
            !RunEngine.CanLeadRun(hand, cardToLead)
        )
        {
            return false;
        }

        if (!hand.TryRemoveCard(cardToLead)) return false;
        
        AdvanceAfterPlay(playerIndex, cardToLead);

        return true;
    }
    private bool TryPlayNextCard(int playerIndex, Card cardToPlay)
    {
        Hand hand = _hands[playerIndex];
        
        if (
            LastPlayedCard is null ||
            !RunEngine.IsLegalNextCard(LastPlayedCard, cardToPlay)
        )
        {
            return false;
        }

        if (!hand.TryRemoveCard(cardToPlay)) return false;

        AdvanceAfterPlay(playerIndex, cardToPlay);
        
        return true;
    }
    private bool TryLeadCardAfterStop(int playerIndex, Card cardToLead)
    {
        Hand hand = _hands[playerIndex];
        
        if (
            playerIndex != CurrentLeaderIndex ||
            LastPlayedCard is null ||
            !RunEngine.CanLeadWithCardAfterStop(hand, cardToLead, LastPlayedCard.Suit)
        )
        {
            return false;
        }

        if (!hand.TryRemoveCard(cardToLead)) return false;

        AdvanceAfterPlay(playerIndex, cardToLead);
        
        return true;
    }
    public bool TryPlay(int playerIndex, Card cardToPlay)
    {
        ValidatePlayerIndex(playerIndex);

        return Phase switch
        {
            RoundPhase.AwaitingOpeningLead => TryLeadOpeningCard(playerIndex, cardToPlay),
            RoundPhase.RunInProgress => TryPlayNextCard(playerIndex, cardToPlay),
            RoundPhase.RunStopped => TryLeadCardAfterStop(playerIndex, cardToPlay),
            RoundPhase.RoundComplete => false,
            _ => throw new InvalidOperationException($"Unknown phase {Phase}")
        };
    }
}