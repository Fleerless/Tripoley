using Microsoft.Extensions.Time.Testing;
using Tripoley.Api.Rooms;

namespace Tripoley.Api.Tests;

public class RoomBotTests
{
    [Fact]
    public void AddBot_InLobby_AddsAReadyBotWithARobotName()
    {
        Room room = new("ABCD", new Random(1));
        room.AddMember("u1", "Jeff");

        RoomMember? bot = room.AddBot();

        Assert.NotNull(bot);
        Assert.True(bot!.IsBot);
        Assert.True(bot.IsReady);
        Assert.NotEqual("Jeff", bot.Player.Name);
        Assert.Equal(2, room.Members().Count);
    }

    [Fact]
    public void AddBot_GivesEachBotADistinctName()
    {
        Room room = new("ABCD", new Random(1));
        room.AddMember("u1", "Jeff");

        var first = room.AddBot()!;
        var second = room.AddBot()!;

        Assert.NotEqual(first.Player.Name, second.Player.Name);
    }

    [Fact]
    public void AddBot_AfterTheGameStarts_ReturnsNull()
    {
        Room room = StartedHumanBotRoom();

        Assert.Null(room.AddBot());
    }

    [Fact]
    public void RemoveBot_InLobby_DropsTheBot()
    {
        Room room = new("ABCD", new Random(1));
        room.AddMember("u1", "Jeff");
        var bot = room.AddBot()!;

        Assert.True(room.RemoveBot(bot.Player.Id));
        Assert.Single(room.Members());
    }

    [Fact]
    public void RemoveBot_ForAHumanPlayer_ReturnsFalse()
    {
        Room room = new("ABCD", new Random(1));
        var human = room.AddMember("u1", "Jeff")!;

        Assert.False(room.RemoveBot(human.Player.Id));
    }

    [Fact]
    public void Registry_WhenTheLastHumanLeavesABotRoom_RemovesTheRoom()
    {
        InMemoryRoomRegistry registry = new();
        Room room = registry.Create();
        room.AddMember("u1", "Jeff");
        room.AddBot();

        registry.Leave("u1");

        Assert.Null(registry.Find(room.Code));
    }

    [Fact]
    public void WhenEveryHumanDisconnects_ABotRoomBecomesIdleReapable()
    {
        FakeTimeProvider time = new();
        Room room = new("ABCD", timeProvider: time);
        room.AddMember("u1", "Jeff");
        room.AddBot();

        room.MarkDisconnected("u1");

        Assert.True(room.IsAbandonedSince(time.GetUtcNow()));
    }

    [Fact]
    public void BotAggression_DefaultsToTheMiddle()
    {
        Room room = new("ABCD", new Random(1));

        Assert.Equal(0.5, room.BotAggression);
    }

    [Theory]
    [InlineData(0.8, 0.8)]
    [InlineData(-1.0, 0.0)]
    [InlineData(2.0, 1.0)]
    [InlineData(double.NaN, 0.5)]
    [InlineData(double.PositiveInfinity, 0.5)]
    public void SetBotAggression_ClampsToTheUnitIntervalAndIgnoresNonFinite(double input, double expected)
    {
        Room room = new("ABCD", new Random(1));

        room.SetBotAggression(input);

        Assert.Equal(expected, room.BotAggression);
    }

    private static Room StartedHumanBotRoom()
    {
        Room room = new("ABCD", new Random(1),
            dealAnimationDuration: TimeSpan.Zero, heartsRevealDuration: TimeSpan.Zero);
        room.AddMember("u1", "Jeff");
        room.SetReady("u1", true);
        room.AddBot();
        room.StartGame();
        return room;
    }
}
