using Tripoley.Engine;

namespace Tripoley.Api.Rooms;

public sealed class RoomMember(Player player, string userId, bool isBot = false, Guid? accountId = null)
{
    public Player Player { get; } = player;
    public string UserId { get; } = userId;
    public bool IsBot { get; } = isBot;
    public Guid? AccountId { get; } = accountId;
    public bool IsReady { get; set; } = false;
    public bool IsConnected { get; set; } = true;
}
