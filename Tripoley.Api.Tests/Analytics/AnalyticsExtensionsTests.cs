using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using PostHog;
using Tripoley.Api.Analytics;

namespace Tripoley.Api.Tests.Analytics;

public class AnalyticsExtensionsTests
{
    private static Type RegisteredSink(string? projectToken)
    {
        var builder = Host.CreateApplicationBuilder();
        if (projectToken is not null)
            builder.Configuration[AnalyticsExtensions.ProjectTokenKey] = projectToken;

        builder.AddGameAnalytics();

        return builder.Services.Single(descriptor => descriptor.ServiceType == typeof(IGameAnalytics)).ImplementationType!;
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void AddGameAnalytics_WithoutAProjectToken_UsesTheNullSink(string? projectToken) =>
        Assert.Equal(typeof(NullGameAnalytics), RegisteredSink(projectToken));

    [Fact]
    public void AddGameAnalytics_WithAProjectToken_UsesPostHog() =>
        Assert.Equal(typeof(PostHogGameAnalytics), RegisteredSink("phc_test_token"));

    [Fact]
    public void AddGameAnalytics_WithAProjectToken_BindsTheTokenIntoThePostHogClientOptions()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration[AnalyticsExtensions.ProjectTokenKey] = "phc_test_token";
        builder.AddGameAnalytics();

        using var host = builder.Build();

        Assert.IsType<PostHogGameAnalytics>(host.Services.GetRequiredService<IGameAnalytics>());
        Assert.Equal("phc_test_token", host.Services.GetRequiredService<IOptions<PostHogOptions>>().Value.ProjectToken);
    }
}
