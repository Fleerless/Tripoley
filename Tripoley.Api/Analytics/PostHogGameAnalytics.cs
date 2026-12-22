namespace Tripoley.Api.Analytics;

using PostHog;

public sealed class PostHogGameAnalytics(IPostHogClient client, ILogger<PostHogGameAnalytics> logger) : IGameAnalytics
{
    public void Track(string distinctId, string eventName, IReadOnlyDictionary<string, object>? properties = null)
    {
        try
        {
            client.Capture(distinctId, eventName, properties?.ToDictionary(pair => pair.Key, pair => pair.Value));
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Failed to capture analytics event {EventName}.", eventName);
        }
    }
}
