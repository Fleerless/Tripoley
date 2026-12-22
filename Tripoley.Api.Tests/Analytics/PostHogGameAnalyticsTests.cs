using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using PostHog;
using Tripoley.Api.Analytics;

namespace Tripoley.Api.Tests.Analytics;

public class PostHogGameAnalyticsTests
{
    private static PostHogGameAnalytics Build(IPostHogClient client) =>
        new(client, NullLogger<PostHogGameAnalytics>.Instance);

    [Fact]
    public void Track_ForwardsTheDistinctIdEventAndProperties()
    {
        var client = Substitute.For<IPostHogClient>();

        Build(client).Track("user-1", AnalyticsEvents.RoomCreated, new Dictionary<string, object> { ["ante_amount"] = 2 });

        client.Received(1).Capture("user-1", AnalyticsEvents.RoomCreated,
            Arg.Is<Dictionary<string, object>>(properties => (int)properties["ante_amount"] == 2),
            Arg.Any<GroupCollection?>(), Arg.Any<PostHog.Features.FeatureFlagEvaluations?>(), Arg.Any<DateTimeOffset?>());
    }

    [Fact]
    public void Track_WhenTheClientThrows_DoesNotPropagateTheFailureToGameplay()
    {
        var client = Substitute.For<IPostHogClient>();
        client.Capture(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<Dictionary<string, object>?>(), Arg.Any<GroupCollection?>(),
                Arg.Any<PostHog.Features.FeatureFlagEvaluations?>(), Arg.Any<DateTimeOffset?>())
            .Throws(new InvalidOperationException("posthog down"));

        var exception = Record.Exception(() => Build(client).Track("user-1", AnalyticsEvents.RoomJoined));

        Assert.Null(exception);
    }
}
