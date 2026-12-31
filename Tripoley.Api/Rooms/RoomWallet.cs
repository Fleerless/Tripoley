using Tripoley.Engine;

namespace Tripoley.Api.Rooms;

internal sealed class RoomWallet
{
    private bool _settled;
    private readonly HashSet<string> _appliedPurchases = [];
    private readonly List<WalletSettlement> _pendingLeaverRefunds = [];

    public bool IsSettled => _settled;

    // Wallet-backed seats: real accounts only, never bots or guests. Buy-in and
    // settlement project the SAME set so a seat can't be charged but not paid.
    public static IEnumerable<RoomMember> MembersOf(IEnumerable<RoomMember> members) =>
        members.Where(member => !member.IsBot && member.AccountId is not null);

    public IReadOnlyList<Guid> AccountIds(IEnumerable<RoomMember> members) =>
        MembersOf(members).Select(member => member.AccountId!.Value).ToList();

    public void ApplyBuyIns(IEnumerable<RoomMember> members, IReadOnlyDictionary<Guid, int> amounts)
    {
        foreach (RoomMember member in MembersOf(members))
        {
            if (!amounts.TryGetValue(member.AccountId!.Value, out int amount)) continue;

            Player player = member.Player;
            int delta = amount - player.ChipCount;
            if (delta > 0) player.AddChips(delta);
            else if (delta < 0) player.TryRemoveChips(-delta);
        }
    }

    public bool TryTopUp(RoomMember? seatable, string purchaseId, int chips)
    {
        if (_appliedPurchases.Contains(purchaseId)) return true;
        if (seatable is null) return false;

        seatable.Player.AddChips(chips);
        _appliedPurchases.Add(purchaseId);
        return true;
    }

    public IReadOnlyList<WalletSettlement> Settle(IEnumerable<RoomMember> members)
    {
        if (_settled) return [];

        _settled = true;
        return MembersOf(members)
            .Select(member => new WalletSettlement(member.AccountId!.Value, member.Player.ChipCount))
            .ToList();
    }

    public void RefundLeaver(RoomMember member)
    {
        if (_settled || member.AccountId is not { } account) return;

        _pendingLeaverRefunds.Add(new WalletSettlement(account, member.Player.ChipCount));
    }

    public IReadOnlyList<WalletSettlement> TakePendingRefunds()
    {
        WalletSettlement[] refunds = [.. _pendingLeaverRefunds];
        _pendingLeaverRefunds.Clear();
        return refunds;
    }
}
