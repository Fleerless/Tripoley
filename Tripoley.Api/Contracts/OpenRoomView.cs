namespace Tripoley.Api.Contracts;

public sealed record OpenRoomView(string Code, int PlayerCount, int Capacity,
    int AntePerDeal, int MaxRaise);
