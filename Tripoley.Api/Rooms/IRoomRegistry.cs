namespace Tripoley.Api.Rooms;

public interface IRoomRegistry
{
    Room Create();
    Room? Find(string code);
    Room? FindByUserId(string userId);
    Room? Leave(string userId);
    IReadOnlyList<Room> OpenRooms();
    IReadOnlyList<Room> InProgressRooms();
    void Remove(string code);
    IReadOnlyList<Room> FindIdle(DateTimeOffset cutoff);
}
