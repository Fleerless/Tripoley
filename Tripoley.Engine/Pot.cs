namespace Tripoley.Engine;

public sealed class Pot : ChipPool
{
    private readonly Dictionary<int, int> _committed = [];

    public int CurrentBet { get; private set; }

    public Pot() : base(ChipPoolType.Pot) { }

    public int CommittedBy(int seatIndex) => _committed.GetValueOrDefault(seatIndex);

    public int AmountToCall(int seatIndex) => CurrentBet - CommittedBy(seatIndex);

    public void Commit(Player player, int seatIndex, int amount)
    {
        ArgumentNullException.ThrowIfNull(player);
        ArgumentOutOfRangeException.ThrowIfNegative(amount);

        if (!player.TryRemoveChips(amount))
        {
            throw new InvalidOperationException("Player has insufficient chips to commit to the pot.");
        }

        AddChips(amount);
        int committed = CommittedBy(seatIndex) + amount;
        _committed[seatIndex] = committed;
        if (committed > CurrentBet) CurrentBet = committed;
    }

    public void Award(Player player, int amount)
    {
        ArgumentNullException.ThrowIfNull(player);

        RemoveChips(amount);
        player.AddChips(amount);
        _committed.Clear();
        CurrentBet = 0;
    }
}
