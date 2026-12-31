using Tripoley.Api.Bots;
using Tripoley.Api.Stats;
using Tripoley.Engine;

namespace Tripoley.Api.Rooms;

public sealed class Room(string code, Random? random = null, TimeProvider? timeProvider = null,
    TimeSpan? dealAnimationDuration = null, TimeSpan? revealDuration = null,
    int anteAmount = Game.DefaultAnteAmount, int betLimit = Game.DefaultBetLimit)
{
    public string Code { get; } = code;
    public RoomState State { get; private set; } = RoomState.Lobby;
    public Game? Game { get; private set; }

    public int AnteAmount { get; } = anteAmount;
    public int MaxRaise { get; } = betLimit;
    public int AntePerDeal => AnteAmount * ChipPools.PoolCount;

    public DateTimeOffset? EmptySince { get; private set; }

    private readonly List<RoomMember> _members = [];
    private readonly object _lock = new();
    private readonly Random _random = random ?? Random.Shared;
    private readonly TimeProvider _time = timeProvider ?? TimeProvider.System;
    private static readonly TimeSpan PokerConfirmTimeout = TimeSpan.FromSeconds(30);
    private DateTimeOffset? _pokerConfirmDeadline;
    private static readonly TimeSpan AnteTimeout = TimeSpan.FromSeconds(30);
    private DateTimeOffset? _anteDeadline;
    private readonly TimeSpan _dealAnimationDuration = dealAnimationDuration ?? TimeSpan.FromSeconds(2);
    private readonly TimeSpan _revealDuration = revealDuration ?? TimeSpan.FromSeconds(5);
    private DateTimeOffset? _transitionDeadline;
    private double _botAggression = DefaultBotAggression;
    private const double DefaultBotAggression = 0.5;
    private bool _startInitiated;
    private bool _walletSettled;
    private long _broadcastSequence;
    private readonly HashSet<string> _appliedPurchases = [];
    private readonly List<WalletSettlement> _pendingLeaverRefunds = [];

    public event Action<string>? MemberAdded;
    public event Action<IReadOnlyList<AccountEvent>>? OutcomesProduced;

    public RoomMember? AddMember(string userId, string name, Guid? accountId = null)
    {
        RoomMember member;
        lock (_lock)
        {
            if (State != RoomState.Lobby) return null;
            if (_members.Count >= Game.MaxPlayerCount) return null;

            member = new RoomMember(new Player(Game.StartingChips, name), userId, accountId: accountId);
            _members.Add(member);
            RefreshEmptySince();
        }

        MemberAdded?.Invoke(userId);
        return member;
    }

    public RoomMember? AddBot()
    {
        lock (_lock)
        {
            if (State != RoomState.Lobby) return null;
            if (_members.Count >= Game.MaxPlayerCount) return null;

            string name = BotNames.PickUnused(_members.Select(member => member.Player.Name), _random);
            var bot = new RoomMember(new Player(Game.StartingChips, name), $"bot:{Guid.NewGuid()}", isBot: true)
            {
                IsReady = true,
            };
            _members.Add(bot);
            RefreshEmptySince();
            return bot;
        }
    }

    public bool RemoveBot(Guid botPlayerId)
    {
        lock (_lock)
        {
            if (State != RoomState.Lobby) return false;

            var bot = _members.FirstOrDefault(member => member.IsBot && member.Player.Id == botPlayerId);
            if (bot is null) return false;

            _members.Remove(bot);
            RefreshEmptySince();
            return true;
        }
    }

    public double BotAggression
    {
        get { lock (_lock) { return _botAggression; } }
    }

    public void SetBotAggression(double value)
    {
        if (!double.IsFinite(value)) return;
        lock (_lock)
        {
            _botAggression = Math.Clamp(value, 0.0, 1.0);
        }
    }

    public bool HasHumans()
    {
        lock (_lock)
        {
            return _members.Any(member => !member.IsBot);
        }
    }

    public bool HasConnectedHuman()
    {
        lock (_lock)
        {
            return _members.Any(member => !member.IsBot && member.IsConnected);
        }
    }

    public bool SetReady(string userId, bool isReady)
    {
        lock (_lock)
        {
            var member = FindMemberNoLock(userId);
            if (member is null) return false;

            member.IsReady = isReady;
            return true;
        }
    }

    public RoomMember? MarkDisconnected(string userId) => SetConnected(userId, false);

    public RoomMember? MarkConnected(string userId) => SetConnected(userId, true);

    private RoomMember? SetConnected(string userId, bool isConnected)
    {
        lock (_lock)
        {
            var member = FindMemberNoLock(userId);
            if (member is null) return null;

            member.IsConnected = isConnected;
            RefreshEmptySince();
            return member;
        }
    }

    public bool IsAbandonedSince(DateTimeOffset cutoff)
    {
        lock (_lock)
        {
            return EmptySince is { } since && since <= cutoff;
        }
    }

    public bool TryBeginStart()
    {
        lock (_lock)
        {
            if (_startInitiated || !CanStartNoLock()) return false;
            _startInitiated = true;
            return true;
        }
    }

    public void AbortStart()
    {
        lock (_lock)
        {
            _startInitiated = false;
        }
    }

    public bool StartGame()
    {
        lock (_lock)
        {
            if (!CanStartNoLock()) return false;

            Game = new Game(_members.Select(member => member.Player), _random, betLimit: MaxRaise, anteAmount: AnteAmount);
            Game.StartNewDeal();
            BeginDealTransition();
            State = RoomState.InProgress;
            _startInitiated = false;
            PublishGameStartedNoLock();
            return true;
        }
    }

    private bool CanStartNoLock() =>
        State == RoomState.Lobby
        && _members.Count >= Game.MinPlayerCount
        && _members.All(member => member.IsReady && member.IsConnected);

    // Wallet-backed seats: real accounts only, never bots or guests. Buy-in and
    // settlement project the SAME set so a seat can't be charged but not paid.
    private IEnumerable<RoomMember> WalletMembersNoLock() =>
        _members.Where(member => !member.IsBot && member.AccountId is not null);

    public IReadOnlyList<Guid> WalletAccountIds()
    {
        lock (_lock)
        {
            return WalletMembersNoLock()
                .Select(member => member.AccountId!.Value)
                .ToList();
        }
    }

    public void ApplyBuyIns(IReadOnlyDictionary<Guid, int> amounts)
    {
        lock (_lock)
        {
            foreach (RoomMember member in WalletMembersNoLock())
            {
                if (!amounts.TryGetValue(member.AccountId!.Value, out int amount)) continue;

                Player player = member.Player;
                int delta = amount - player.ChipCount;
                if (delta > 0) player.AddChips(delta);
                else if (delta < 0) player.TryRemoveChips(-delta);
            }
        }
    }

    public bool CanTopUp(Guid accountId)
    {
        lock (_lock)
        {
            return SeatableMemberNoLock(accountId) is not null;
        }
    }

    public bool TryTopUp(Guid accountId, string purchaseId, int chips)
    {
        lock (_lock)
        {
            if (_appliedPurchases.Contains(purchaseId)) return true;

            RoomMember? member = SeatableMemberNoLock(accountId);
            if (member is null) return false;

            member.Player.AddChips(chips);
            _appliedPurchases.Add(purchaseId);
            return true;
        }
    }

    private RoomMember? SeatableMemberNoLock(Guid accountId)
    {
        if (State != RoomState.InProgress || Game is null || _walletSettled) return null;

        RoomMember? member = WalletMembersNoLock().FirstOrDefault(m => m.AccountId == accountId);
        return member is not null && !Game.IsAbandoned(member.Player.Id) ? member : null;
    }

    public IReadOnlyList<WalletSettlement> SettleWallets(bool force = false)
    {
        lock (_lock)
        {
            if (_walletSettled) return [];
            // force lets idle teardown settle a room that never reached Completed
            // (the tab was closed mid-game); every other caller settles only a
            // completed game.
            if (!force && State != RoomState.Completed) return [];

            _walletSettled = true;
            return WalletMembersNoLock()
                .Select(member => new WalletSettlement(member.AccountId!.Value, member.Player.ChipCount))
                .ToList();
        }
    }

    public IReadOnlyList<WalletSettlement> TakePendingLeaverRefunds()
    {
        lock (_lock)
        {
            WalletSettlement[] refunds = [.. _pendingLeaverRefunds];
            _pendingLeaverRefunds.Clear();
            return refunds;
        }
    }

    public RoomMember? FindMember(string userId)
    {
        lock (_lock)
        {
            return FindMemberNoLock(userId);
        }
    }
    public IReadOnlyList<RoomMember> Members()
    {
        lock (_lock)
        {
            return _members.ToList();
        }
    }

    public bool TryPlayCard(string userId, Card card)
    {
        lock (_lock)
        {
            if (State != RoomState.InProgress || Game?.CurrentDeal is null) return false;

            int seatIndex = SeatIndexOfNoLock(userId);
            if (seatIndex < 0) return false;

            bool played = Game.TryPlayCard(seatIndex, card);
            PublishOutcomesNoLock();
            if (Game.GamePhase == GamePhase.MichiganComplete)
                _transitionDeadline = _time.GetUtcNow() + _revealDuration;
            return played;
        }
    }

    public bool TrySelectPokerCards(string userId, IReadOnlyList<Card> cards)
    {
        lock (_lock)
        {
            if (State != RoomState.InProgress || Game is null) return false;

            int seatIndex = SeatIndexOfNoLock(userId);
            if (seatIndex < 0) return false;

            bool selected = Game.TrySelectPokerCards(seatIndex, cards);
            PublishOutcomesNoLock();
            RefreshPokerConfirmDeadline();
            return selected;
        }
    }

    public bool TryPokerAction(string userId, PokerActionType action, int amount)
    {
        lock (_lock)
        {
            if (State != RoomState.InProgress || Game is null) return false;

            int seatIndex = SeatIndexOfNoLock(userId);
            if (seatIndex < 0) return false;

            bool acted = Game.TryPokerAction(seatIndex, action, amount);
            PublishOutcomesNoLock();
            RefreshPokerConfirmDeadline();
            return acted;
        }
    }

    public bool ConfirmPokerResult(string userId)
    {
        lock (_lock)
        {
            if (State != RoomState.InProgress || Game is null) return false;

            int seatIndex = SeatIndexOfNoLock(userId);
            if (seatIndex < 0) return false;

            Game.ConfirmPokerResult(seatIndex);
            PublishOutcomesNoLock();
            RefreshPokerConfirmDeadline();
            return true;
        }
    }

    public bool GhostConfirmPoker(string userId)
    {
        lock (_lock)
        {
            if (State != RoomState.InProgress
                || Game?.CurrentPokerRound?.Phase != PokerPhase.AwaitingConfirmation) return false;

            int seatIndex = SeatIndexOfNoLock(userId);
            if (seatIndex < 0) return false;

            Game.GhostConfirmPokerResult(seatIndex);
            PublishOutcomesNoLock();
            RefreshPokerConfirmDeadline();
            return true;
        }
    }

    public bool ForcePokerConfirmIfExpired()
    {
        lock (_lock)
        {
            if (Game is null || _pokerConfirmDeadline is not { } deadline || _time.GetUtcNow() < deadline) return false;

            Game.ForcePokerConfirmTimeout();
            PublishOutcomesNoLock();
            RefreshPokerConfirmDeadline();
            return true;
        }
    }

    private void RefreshPokerConfirmDeadline()
    {
        bool gateOpen = Game?.GamePhase == GamePhase.PokerInProgress
            && Game.CurrentPokerRound?.Phase == PokerPhase.AwaitingConfirmation;
        _pokerConfirmDeadline = gateOpen ? _pokerConfirmDeadline ?? _time.GetUtcNow() + PokerConfirmTimeout : null;
    }

    public bool AdvanceToNextDeal()
    {
        lock (_lock)
        {
            return AdvanceToNextDealNoLock();
        }
    }

    private bool AdvanceToNextDealNoLock()
    {
        if (State != RoomState.InProgress || Game is null) return false;
        if (Game.GamePhase != GamePhase.WaitingForDeal) return false;

        Game.OpenAnteGate(WalletMembersNoLock().Select(member => member.Player.Id).ToHashSet());
        AnteBotsNoLock();
        ReconcileAfterAnteNoLock();

        _anteDeadline = Game.GamePhase == GamePhase.AwaitingAntes
            ? _time.GetUtcNow() + AnteTimeout
            : null;
        return true;
    }

    private void AnteBotsNoLock()
    {
        if (Game is null) return;
        foreach (RoomMember member in _members.Where(member => member.IsBot))
            Game.TryAnte(member.Player.Id);
    }

    private void ReconcileAfterAnteNoLock()
    {
        if (Game is null) return;
        if (Game.GamePhase == GamePhase.GameComplete)
            State = RoomState.Completed;
        else if (Game.GamePhase == GamePhase.DealComplete)
            BeginDealTransition();
    }

    public bool TryAnte(string userId)
    {
        lock (_lock)
        {
            if (State != RoomState.InProgress || Game is null) return false;

            RoomMember? member = FindMemberNoLock(userId);
            if (member is null || !Game.TryAnte(member.Player.Id)) return false;

            ReconcileAfterAnteNoLock();
            if (Game.GamePhase != GamePhase.AwaitingAntes) _anteDeadline = null;
            return true;
        }
    }

    public int? AnteSecondsRemaining()
    {
        lock (_lock)
        {
            if (Game?.GamePhase != GamePhase.AwaitingAntes || _anteDeadline is not { } deadline) return null;
            double seconds = (deadline - _time.GetUtcNow()).TotalSeconds;
            return (int)Math.Ceiling(Math.Max(0, seconds));
        }
    }

    public IReadOnlyList<string> OverdueAnteUserIds()
    {
        lock (_lock)
        {
            if (Game?.GamePhase != GamePhase.AwaitingAntes) return [];
            if (_anteDeadline is not { } deadline || _time.GetUtcNow() < deadline) return [];

            return _members
                .Where(member => !member.IsBot && Game.OwesAnte(member.Player.Id))
                .Select(member => member.UserId)
                .ToList();
        }
    }

    private void BeginDealTransition()
    {
        _transitionDeadline = Game?.GamePhase == GamePhase.DealComplete
            ? _time.GetUtcNow() + _dealAnimationDuration
            : null;
    }

    public bool AdvanceTransitionIfDue()
    {
        lock (_lock)
        {
            if (Game is null || _transitionDeadline is not { } deadline || _time.GetUtcNow() < deadline)
                return false;

            switch (Game.GamePhase)
            {
                case GamePhase.DealComplete:
                    Game.StartHeartsPhase();
                    PublishOutcomesNoLock();
                    _transitionDeadline = _time.GetUtcNow() + _revealDuration;
                    return true;
                case GamePhase.HeartsInProgress:
                    Game.StartPokerPhase();
                    _transitionDeadline = null;
                    return true;
                case GamePhase.MichiganComplete:
                    _transitionDeadline = null;
                    Game.EndMichiganSummary();
                    AdvanceToNextDealNoLock();
                    return true;
                default:
                    _transitionDeadline = null;
                    return false;
            }
        }
    }

    public bool Leave(string userId)
    {
        lock (_lock)
        {
            var member = FindMemberNoLock(userId);
            if (member is null) return false;

            bool otherHumansRemain = _members.Any(other => !other.IsBot && other.UserId != userId);

            if (State == RoomState.InProgress && Game is not null && !Game.IsAbandoned(member.Player.Id) && otherHumansRemain)
            {
                Game.Abandon(member.Player.Id);
                PublishOutcomesNoLock();
                ApplyPostAbandonTransitionNoLock();
            }
            else if (State == RoomState.InProgress && member.AccountId is { } leaverAccount && !_walletSettled)
            {
                _pendingLeaverRefunds.Add(new WalletSettlement(leaverAccount, member.Player.ChipCount));
            }

            _members.Remove(member);
            RefreshEmptySince();
            return true;
        }
    }

    public bool CashOutAtGate(string userId)
    {
        lock (_lock)
        {
            RoomMember? member = FindMemberNoLock(userId);
            if (member is null) return false;

            if (member.AccountId is { } leaverAccount && !_walletSettled)
                _pendingLeaverRefunds.Add(new WalletSettlement(leaverAccount, member.Player.ChipCount));

            if (State == RoomState.InProgress && Game is not null && !Game.IsAbandoned(member.Player.Id))
            {
                Game.Abandon(member.Player.Id, forfeitChips: false);
                PublishOutcomesNoLock();
                ApplyPostAbandonTransitionNoLock();
            }

            _members.Remove(member);
            RefreshEmptySince();
            return true;
        }
    }

    private void ApplyPostAbandonTransitionNoLock()
    {
        if (Game is null) return;

        if (Game.GamePhase == GamePhase.GameComplete)
            State = RoomState.Completed;
        else if (Game.GamePhase == GamePhase.WaitingForDeal)
            AdvanceToNextDealNoLock();
        else if (Game.GamePhase == GamePhase.MichiganComplete)
            _transitionDeadline = _time.GetUtcNow() + _revealDuration;
        else if (Game.GamePhase == GamePhase.DealComplete)
            BeginDealTransition();

        if (Game.GamePhase != GamePhase.AwaitingAntes) _anteDeadline = null;
    }

    // Keep `read` CPU-only: no I/O, so the lock is never held across an await.
    public T ReadGame<T>(Func<Game, IReadOnlyList<RoomMember>, T> read)
    {
        lock (_lock)
        {
            if (Game is null) throw new InvalidOperationException("No game in progress.");
            return read(Game, _members);
        }
    }

    public (T Result, long Sequence) ReadGameSequenced<T>(Func<Game, IReadOnlyList<RoomMember>, T> read)
    {
        lock (_lock)
        {
            if (Game is null) throw new InvalidOperationException("No game in progress.");
            return (read(Game, _members), ++_broadcastSequence);
        }
    }

    private void PublishGameStartedNoLock()
    {
        List<AccountEvent> events = [.. WalletMembersNoLock().Select(member => (AccountEvent)new GameStarted(member.AccountId!.Value))];
        if (events.Count > 0) OutcomesProduced?.Invoke(events);
    }

    private void PublishOutcomesNoLock()
    {
        if (Game is null) return;

        IReadOnlyList<GameOutcome> outcomes = Game.DrainOutcomes();
        List<AccountEvent> events = [.. outcomes.SelectMany(AccountEventsFor)];
        if (events.Count > 0) OutcomesProduced?.Invoke(events);
    }

    private IEnumerable<AccountEvent> AccountEventsFor(GameOutcome outcome)
    {
        switch (outcome)
        {
            case MichiganRoundWon won:
                if (AccountOfSeatNoLock(won.SeatIndex) is { } michiganWinner)
                    yield return new MichiganRoundWin(michiganWinner);
                break;

            case HeartsSettled settled:
                foreach (var bySeat in settled.Awards.GroupBy(award => award.SeatIndex))
                    if (AccountOfSeatNoLock(bySeat.Key) is { } holder)
                        yield return new HeartsPayout(holder, bySeat.Select(award => award.Pool).ToHashSet());
                break;

            case PokerRoundResolved resolved:
                foreach (int seat in resolved.DealtInSeats)
                    if (AccountOfSeatNoLock(seat) is { } player)
                        yield return new PokerHandPlayed(player, resolved.Winners.FirstOrDefault(winner => winner.SeatIndex == seat));
                break;
        }
    }

    private Guid? AccountOfSeatNoLock(int seatIndex)
    {
        if (Game?.CurrentDeal is not { } deal) return null;

        Guid playerId = deal.Seats[seatIndex].Player.Id;
        RoomMember? member = _members.FirstOrDefault(candidate => candidate.Player.Id == playerId);
        return member is { IsBot: false, AccountId: { } accountId } ? accountId : null;
    }

    private RoomMember? FindMemberNoLock(string userId) =>
        _members.FirstOrDefault(member => member.UserId == userId);

    private int SeatIndexOfNoLock(string userId)
    {
        if (Game?.CurrentDeal is not { } deal) return -1;

        var member = FindMemberNoLock(userId);
        if (member is null) return -1;

        for (int index = 0; index < deal.Seats.Count; index++)
            if (deal.Seats[index].Player.Id == member.Player.Id) return index;

        return -1;
    }

    private void RefreshEmptySince()
    {
        bool anyConnectedHuman = _members.Any(member => !member.IsBot && member.IsConnected);
        bool away = _members.Count > 0 && !anyConnectedHuman;
        EmptySince = away ? EmptySince ?? _time.GetUtcNow() : null;
    }
}
