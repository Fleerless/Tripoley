namespace Tripoley.Api.Analytics;

using PostHog;

public static class AnalyticsExtensions
{
    public const string ProjectTokenKey = "PostHog:ProjectToken";

    public static IHostApplicationBuilder AddGameAnalytics(this IHostApplicationBuilder builder)
    {
        if (string.IsNullOrWhiteSpace(builder.Configuration[ProjectTokenKey]))
        {
            builder.Services.AddSingleton<IGameAnalytics, NullGameAnalytics>();
            return builder;
        }

        builder.AddPostHog();
        builder.Services.AddSingleton<IGameAnalytics, PostHogGameAnalytics>();
        return builder;
    }
}
