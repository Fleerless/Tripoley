using System.Diagnostics;
using Microsoft.AspNetCore.SignalR;
using NSubstitute;
using Tripoley.Api.Hubs;
using Tripoley.Api.Observability;
using Tripoley.Api.Rooms;

namespace Tripoley.Api.Tests;

public class ObservabilityHubFilterTests
{
    [Fact]
    public async Task InvokeMethodAsync_StartsActivityTaggedWithMethodUserAndRoom()
    {
        var registry = new InMemoryRoomRegistry();
        Room room = registry.Create();
        room.AddMember("user-1", "Jeff");

        using var listener = SampleHubActivities();
        var filter = new ObservabilityHubFilter(registry);

        Activity? captured = null;
        var result = await filter.InvokeMethodAsync(
            BuildInvocation("user-1"),
            _ =>
            {
                captured = Activity.Current;
                return ValueTask.FromResult<object?>("ok");
            });

        Assert.Equal("ok", result);
        Assert.NotNull(captured);
        Assert.Equal(nameof(SampleHub.Ping), captured!.OperationName);
        Assert.Equal(nameof(SampleHub.Ping), captured.GetTagItem("hub.method"));
        Assert.Equal("user-1", captured.GetTagItem("user.id"));
        Assert.Equal(room.Code, captured.GetTagItem("room.code"));
        Assert.Equal(ActivityStatusCode.Unset, captured.Status);
    }

    [Fact]
    public async Task InvokeMethodAsync_WhenNextThrows_MarksErrorAndRethrows()
    {
        var registry = new InMemoryRoomRegistry();
        using var listener = SampleHubActivities();
        var filter = new ObservabilityHubFilter(registry);

        Activity? captured = null;
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            filter.InvokeMethodAsync(
                BuildInvocation("user-1"),
                _ =>
                {
                    captured = Activity.Current;
                    throw new InvalidOperationException("boom");
                }).AsTask());

        Assert.NotNull(captured);
        Assert.Equal(ActivityStatusCode.Error, captured!.Status);
    }

    private static ActivityListener SampleHubActivities()
    {
        var listener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == TripoleyTelemetry.HubActivitySourceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
        };
        ActivitySource.AddActivityListener(listener);
        return listener;
    }

    private static HubInvocationContext BuildInvocation(string userId)
    {
        var context = Substitute.For<HubCallerContext>();
        context.UserIdentifier.Returns(userId);
        var method = typeof(SampleHub).GetMethod(nameof(SampleHub.Ping))!;
        return new HubInvocationContext(context, Substitute.For<IServiceProvider>(),
            new SampleHub(), method, Array.Empty<object?>());
    }

    private sealed class SampleHub : Hub
    {
        public void Ping() { }
    }
}
