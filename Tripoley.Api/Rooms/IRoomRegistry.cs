namespace Tripoley.Api.Rooms;

public interface IRoomRegistry
{
    Room Create(int anteAmount = Tripoley.Engine.Game.DefaultAnteAmount,
        int betLimit = Tripoley.Engine.Game.DefaultBetLimit);
    Room? Find(string code);
    Room? FindByUserId(string userId);
    Room? Leave(string userId);
    Room? CashOutAtGate(string userId);
    IReadOnlyList<Room> OpenRooms();
    IReadOnlyList<Room> InProgressRooms();
    void Remove(string code);
    IReadOnlyList<Room> FindIdle(DateTimeOffset cutoff);
}
