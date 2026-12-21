using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Tripoley.Api.Stats;
using Tripoley.Data;

namespace Tripoley.Api.Tests.Stats;

public class StatsRecorderTests
{
    private static (StatsRecorder Recorder, IAccountStatsRepository Repository) Build()
    {
        var repository = Substitute.For<IAccountStatsRepository>();
        var provider = new ServiceCollection().AddScoped(_ => repository).BuildServiceProvider();
        var recorder = new StatsRecorder(new OutcomeChannel(), provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<StatsRecorder>.Instance);
        return (recorder, repository);
    }

    [Fact]
    public async Task RecordAsync_AppliesTheEvaluatedDeltaAndAchievements()
    {
        var (recorder, repository) = Build();
        Guid account = Guid.NewGuid();

        await recorder.RecordAsync(new MichiganRoundWin(account), CancellationToken.None);

        await repository.Received(1).ApplyAsync(account, new StatsDelta(MichiganRoundsWon: 1),
            Arg.Is<IReadOnlyCollection<AchievementType>>(types => types.Single() == AchievementType.MichiganRoundWin),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RecordAsync_WhenTheDatabaseFails_LogsAndDoesNotThrow()
    {
        var (recorder, repository) = Build();
        repository.ApplyAsync(default, default!, default!, default).ReturnsForAnyArgs(Task.FromException(new InvalidOperationException("db down")));

        await recorder.RecordAsync(new GameStarted(Guid.NewGuid()), CancellationToken.None);
    }
}
