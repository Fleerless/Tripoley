using System.Net.Http;
using Tripoley.Api.Tests.Auth;

namespace Tripoley.Api.Tests;

public sealed class CorsTests : IDisposable
{
    private readonly TestWebAppFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Theory]
    [InlineData("https://tripoley.jeffreyfleer.com")]
    [InlineData("capacitor://localhost")]
    [InlineData("https://localhost")]
    public async Task Preflight_FromAnAllowedOrigin_IsAllowed(string origin)
    {
        var response = await SendPreflightAsync(origin);

        Assert.Equal(origin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Fact]
    public async Task Preflight_FromAnUnknownOrigin_IsNotAllowed()
    {
        var response = await SendPreflightAsync("https://evil.example.com");

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private async Task<HttpResponseMessage> SendPreflightAsync(string origin)
    {
        using var request = new HttpRequestMessage(HttpMethod.Options, "/version");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        return await factory.CreateClient().SendAsync(request);
    }
}
