using Microsoft.Extensions.Hosting;
using Tripoley.Data;

namespace Tripoley.Api.Stats;

public sealed class StatsRecorder(
    OutcomeChannel channel,
    IServiceScopeFactory scopeFactory,
    ILogger<StatsRecorder> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (AccountEvent accountEvent in channel.Reader.ReadAllAsync(stoppingToken))
            await RecordAsync(accountEvent, stoppingToken);
    }

    public async Task RecordAsync(AccountEvent accountEvent, CancellationToken cancellationToken)
    {
        try
        {
            var (delta, unlocked) = AchievementEvaluator.Evaluate(accountEvent);
            using var scope = scopeFactory.CreateScope();
            var stats = scope.ServiceProvider.GetRequiredService<IAccountStatsRepository>();
            await stats.ApplyAsync(accountEvent.AccountId, delta, unlocked, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to record {Event} for account {AccountId}.",
                accountEvent.GetType().Name, accountEvent.AccountId);
        }
    }
}
