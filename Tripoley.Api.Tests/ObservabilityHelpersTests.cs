using Microsoft.AspNetCore.Http;
using Tripoley.Api.Observability;

namespace Tripoley.Api.Tests;

public class ObservabilityHelpersTests
{
    [Theory]
    [InlineData("/health")]
    [InlineData("/health/ready")]
    public void IsHealthCheckRequest_TrueForHealthEndpoints(string path)
    {
        Assert.True(ObservabilityHelpers.IsHealthCheckRequest(new PathString(path)));
    }

    [Theory]
    [InlineData("/auth/guest")]
    [InlineData("/version")]
    [InlineData("/healthy")]
    public void IsHealthCheckRequest_FalseForOtherPaths(string path)
    {
        Assert.False(ObservabilityHelpers.IsHealthCheckRequest(new PathString(path)));
    }
}
