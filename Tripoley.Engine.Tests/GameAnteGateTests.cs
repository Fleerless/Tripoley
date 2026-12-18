namespace Tripoley.Engine.Tests;

public class GameAnteGateTests
{
    [Fact]
    public void OpenAnteGate_FromWaitingForDeal_WaitsOnEveryEligiblePlayerWithoutDealing()
    {
        Player[] players = CreatePlayers(3);
        Game game = new(players);

        game.OpenAnteGate();

        Assert.Equal(GamePhase.AwaitingAntes, game.GamePhase);
        Assert.Null(game.CurrentDeal);
        Assert.Equal(0, game.DealNumber);
        Assert.All(players, player => Assert.True(game.OwesAnte(player.Id)));
        Assert.All(players, player => Assert.Equal(100, player.ChipCount));
        Assert.Equal(0, TotalPoolChips(game));
    }

    [Fact]
    public void Constructor_ForwardsTheAnteAmountToThePools()
    {
        Game game = new(CreatePlayers(3), anteAmount: 4);

        Assert.Equal(4, game.Pools.AnteAmount);
        Assert.Equal(4 * ChipPools.PoolCount, game.Pools.AnteCost);
    }

    [Fact]
    public void OpenAnteGate_WhenFewerThanTwoCanAffordTheAnte_EndsTheGame()
    {
        Player[] players =
        [
            new Player(chipCount: 100, name: "Jeff"),
            new Player(chipCount: 5, name: "Broke Bob"),
        ];
        Game game = new(players);

        game.OpenAnteGate();

        Assert.Equal(GamePhase.GameComplete, game.GamePhase);
        Assert.Null(game.CurrentDeal);
    }

    [Fact]
    public void TryAnte_OnceEveryoneConsents_DealsAndCollectsTheAnte()
    {
        Player[] players = CreatePlayers(3);
        Game game = new(players);
        game.OpenAnteGate();

        Assert.True(game.TryAnte(players[0].Id));
        Assert.Equal(GamePhase.AwaitingAntes, game.GamePhase);
        Assert.True(game.TryAnte(players[1].Id));
        Assert.True(game.TryAnte(players[2].Id));

        Assert.Equal(GamePhase.DealComplete, game.GamePhase);
        Assert.Equal(1, game.DealNumber);
        Assert.NotNull(game.CurrentDeal);
        Assert.All(players, player => Assert.Equal(91, player.ChipCount));
        Assert.Equal(3 * 9, TotalPoolChips(game));
    }

    [Fact]
    public void TryAnte_ForAPlayerWhoHasAlreadyAnted_ReturnsFalse()
    {
        Player[] players = CreatePlayers(3);
        Game game = new(players);
        game.OpenAnteGate();

        Assert.True(game.TryAnte(players[0].Id));
        Assert.False(game.TryAnte(players[0].Id));
        Assert.False(game.OwesAnte(players[0].Id));
    }

    [Fact]
    public void TryAnte_WhenNotAtTheGate_ReturnsFalse()
    {
        Player[] players = CreatePlayers(2);
        Game game = new(players);

        Assert.False(game.TryAnte(players[0].Id));
        Assert.False(game.OwesAnte(players[0].Id));
    }

    [Fact]
    public void OpenAnteGate_WhenNotWaitingForDeal_DoesNothing()
    {
        Player[] players = CreatePlayers(2);
        Game game = new(players);
        game.OpenAnteGate();

        game.OpenAnteGate();

        Assert.Equal(GamePhase.AwaitingAntes, game.GamePhase);
    }

    [Fact]
    public void Abandon_AtTheGate_WhenTheLastHoldoutLeaves_DealsTheConsentingPlayers()
    {
        Player[] players = CreatePlayers(3);
        Game game = new(players);
        game.OpenAnteGate();
        game.TryAnte(players[0].Id);
        game.TryAnte(players[1].Id);

        game.Abandon(players[2].Id);

        Assert.Equal(GamePhase.DealComplete, game.GamePhase);
        Assert.Equal(2, game.CurrentDeal!.Seats.Count);
        Assert.DoesNotContain(players[2], game.CurrentDeal.Seats.Select(seat => seat.Player));
        Assert.Equal(91, players[0].ChipCount);
        Assert.Equal(91, players[1].ChipCount);
        Assert.Equal(0, players[2].ChipCount);
        Assert.Equal(2 * 9 + 100, TotalPoolChips(game));
    }

    [Fact]
    public void Abandon_AtTheGate_DroppingBelowTwoPlayers_EndsTheGame()
    {
        Player[] players = CreatePlayers(2);
        Game game = new(players);
        game.OpenAnteGate();

        game.Abandon(players[1].Id);

        Assert.Equal(GamePhase.GameComplete, game.GamePhase);
        Assert.Null(game.CurrentDeal);
    }

    private static Player[] CreatePlayers(int count) =>
        Enumerable
            .Range(1, count)
            .Select(index => new Player(chipCount: 100, name: $"Player {index}"))
            .ToArray();

    private static int TotalPoolChips(Game game) =>
        Enum.GetValues<ChipPoolType>().Sum(type => game.Pools.Get(type).ChipCount);
}
