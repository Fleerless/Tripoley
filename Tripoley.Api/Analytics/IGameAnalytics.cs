namespace Tripoley.Api.Analytics;

public interface IGameAnalytics
{
    void Track(string distinctId, string eventName, IReadOnlyDictionary<string, object>? properties = null);
}
