namespace Tripoley.Api.Analytics;

public sealed class NullGameAnalytics : IGameAnalytics
{
    public void Track(string distinctId, string eventName, IReadOnlyDictionary<string, object>? properties = null)
    {
    }
}
