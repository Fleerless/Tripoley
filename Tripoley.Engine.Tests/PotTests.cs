namespace Tripoley.Engine.Tests;

public class PotTests
{
    [Fact]
    public void Commit_MovesChipsFromPlayerAndTracksTheContribution()
    {
        Pot pot = new Pot();
        Player player = new Player(100, "P0");

        pot.Commit(player, seatIndex: 0, amount: 5);

        Assert.Equal(95, player.ChipCount);
        Assert.Equal(5, pot.ChipCount);
        Assert.Equal(5, pot.CurrentBet);
        Assert.Equal(5, pot.CommittedBy(0));
        Assert.Equal(0, pot.AmountToCall(0));
        Assert.Equal(5, pot.AmountToCall(1));
    }

    [Fact]
    public void CurrentBet_TracksTheHighestSingleContribution()
    {
        Pot pot = new Pot();
        Player bettor = new Player(100, "P0");
        Player raiser = new Player(100, "P1");

        pot.Commit(bettor, 0, 5);
        pot.Commit(raiser, 1, 10);

        Assert.Equal(10, pot.CurrentBet);
        Assert.Equal(5, pot.AmountToCall(0));
    }

    [Fact]
    public void Award_PaysTheWinnerLeavesAnyRemainderAndForgetsPerSeatTracking()
    {
        Pot pot = new Pot();
        Player loser = new Player(100, "P0");
        Player winner = new Player(100, "P1");
        pot.Commit(loser, 0, 5);
        pot.Commit(winner, 1, 5);

        pot.Award(winner, 9);   // split-style payout leaving a one-chip carryover

        Assert.Equal(104, winner.ChipCount);
        Assert.Equal(1, pot.ChipCount);
        Assert.Equal(0, pot.CurrentBet);
        Assert.Equal(0, pot.CommittedBy(0));
        Assert.Equal(0, pot.CommittedBy(1));
        Assert.Equal(0, pot.AmountToCall(0));
    }

    [Fact]
    public void Award_WholePot_LeavesItEmpty()
    {
        Pot pot = new Pot();
        Player winner = new Player(100, "P0");
        pot.Commit(winner, 0, 7);

        pot.Award(winner, pot.ChipCount);

        Assert.Equal(100, winner.ChipCount);
        Assert.Equal(0, pot.ChipCount);
        Assert.Equal(0, pot.CurrentBet);
    }
}
