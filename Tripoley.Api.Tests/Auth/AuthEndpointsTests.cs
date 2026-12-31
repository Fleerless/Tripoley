using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tripoley.Api.Auth;
using Tripoley.Api.Contracts;
using Tripoley.Data;

namespace Tripoley.Api.Tests.Auth;

public sealed class AuthEndpointsTests : IDisposable
{
    private sealed class FakeGoogle : IGoogleTokenValidator
    {
        public GoogleIdentity? Identity { get; set; }

        public Task<GoogleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken = default) =>
            Task.FromResult(idToken == "bad" ? null : Identity);
    }

    private sealed class FakeApple : IAppleTokenValidator
    {
        public AppleIdentity? Identity { get; set; }

        public Task<AppleIdentity?> ValidateAsync(string idToken, CancellationToken cancellationToken = default) =>
            Task.FromResult(idToken == "bad" ? null : Identity);
    }

    private sealed class Factory(FakeGoogle google, FakeApple apple, FakeAccounts accounts) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting($"{JwtOptions.SectionName}:SigningKey", TestTokens.SigningKey);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IGoogleTokenValidator>();
                services.AddSingleton<IGoogleTokenValidator>(google);
                services.RemoveAll<IAppleTokenValidator>();
                services.AddSingleton<IAppleTokenValidator>(apple);
                services.RemoveAll<IAccountRepository>();
                services.AddScoped<IAccountRepository>(_ => accounts);
            });
        }
    }

    private readonly FakeGoogle _google = new();
    private readonly FakeApple _apple = new();
    private readonly FakeAccounts _accounts = new();
    private readonly Factory _factory;
    private readonly HttpClient _client;

    public AuthEndpointsTests()
    {
        _factory = new Factory(_google, _apple, _accounts);
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    [Fact]
    public async Task Guest_IssuesAToken()
    {
        var response = await _client.PostAsJsonAsync("/auth/guest", new GuestRequest("Tabletop Ted"));

        response.EnsureSuccessStatusCode();
        var session = await response.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.False(string.IsNullOrWhiteSpace(session!.Token));
    }

    [Fact]
    public async Task Google_WithAnInvalidToken_IsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync("/auth/google", new OAuthRequest("bad"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Google_WithNoExistingAccount_AsksForAUsername()
    {
        _google.Identity = new GoogleIdentity("google-sub-1", "a@example.com", "Ada");

        var response = await _client.PostAsJsonAsync("/auth/google", new OAuthRequest("good"));

        var body = await response.Content.ReadFromJsonAsync<OAuthAuthResponse>();
        Assert.True(body!.NeedsUsername);
        Assert.Null(body.Token);
    }

    [Fact]
    public async Task Google_WithAnExistingAccount_IssuesAToken()
    {
        _google.Identity = new GoogleIdentity("google-sub-2", "a@example.com", "Ada");
        await _accounts.CreateAsync(ExternalIdentity.Key(ExternalIdentity.Google, "google-sub-2"), "ada", "a@example.com");

        var response = await _client.PostAsJsonAsync("/auth/google", new OAuthRequest("good"));

        var body = await response.Content.ReadFromJsonAsync<OAuthAuthResponse>();
        Assert.False(body!.NeedsUsername);
        Assert.False(string.IsNullOrWhiteSpace(body.Token));
    }

    [Fact]
    public async Task Google_WithAnExistingAccount_SyncsTheLatestGoogleEmail()
    {
        _google.Identity = new GoogleIdentity("google-sub-7", "new@example.com", "Ada");
        var account = await _accounts.CreateAsync(
            ExternalIdentity.Key(ExternalIdentity.Google, "google-sub-7"), "ada7", "old@example.com");

        await _client.PostAsJsonAsync("/auth/google", new OAuthRequest("good"));

        Assert.Equal("new@example.com", (await _accounts.GetAsync(account.Id))!.Email);
    }

    [Fact]
    public async Task GoogleComplete_WithAnInvalidUsername_IsRejected()
    {
        _google.Identity = new GoogleIdentity("google-sub-3", null, null);

        var response = await _client.PostAsJsonAsync("/auth/google/complete", new OAuthCompleteRequest("good", "no"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GoogleComplete_CreatesTheAccountAndIssuesAToken()
    {
        _google.Identity = new GoogleIdentity("google-sub-4", "ada@example.com", "Ada");

        var response = await _client.PostAsJsonAsync("/auth/google/complete", new OAuthCompleteRequest("good", "ada_lovelace"));

        response.EnsureSuccessStatusCode();
        var session = await response.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.False(string.IsNullOrWhiteSpace(session!.Token));
        Assert.NotNull(await _accounts.FindByExternalSubjectAsync(ExternalIdentity.Key(ExternalIdentity.Google, "google-sub-4")));
    }

    [Fact]
    public async Task GoogleComplete_WithATakenUsername_IsAConflict()
    {
        _google.Identity = new GoogleIdentity("google-sub-5", null, null);
        await _accounts.CreateAsync("someone-else", "taken_name", null);

        var response = await _client.PostAsJsonAsync("/auth/google/complete", new OAuthCompleteRequest("good", "taken_name"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Apple_WithAnInvalidToken_IsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync("/auth/apple", new OAuthRequest("bad"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Apple_WithNoExistingAccount_AsksForAUsername()
    {
        _apple.Identity = new AppleIdentity("apple-sub-1", "a@privaterelay.appleid.com");

        var response = await _client.PostAsJsonAsync("/auth/apple", new OAuthRequest("good"));

        var body = await response.Content.ReadFromJsonAsync<OAuthAuthResponse>();
        Assert.True(body!.NeedsUsername);
        Assert.Null(body.Token);
    }

    [Fact]
    public async Task AppleComplete_CreatesAnAccountUnderTheAppleProvider()
    {
        _apple.Identity = new AppleIdentity("shared-sub", "grace@example.com");

        var response = await _client.PostAsJsonAsync("/auth/apple/complete", new OAuthCompleteRequest("good", "grace_apple"));

        response.EnsureSuccessStatusCode();
        Assert.NotNull(await _accounts.FindByExternalSubjectAsync(ExternalIdentity.Key(ExternalIdentity.Apple, "shared-sub")));
        Assert.Null(await _accounts.FindByExternalSubjectAsync(ExternalIdentity.Key(ExternalIdentity.Google, "shared-sub")));
    }

    [Fact]
    public async Task AppleComplete_WithoutAnEmail_StoresNoEmail()
    {
        _apple.Identity = new AppleIdentity("apple-sub-2", null);

        var response = await _client.PostAsJsonAsync("/auth/apple/complete", new OAuthCompleteRequest("good", "apple_ada"));

        response.EnsureSuccessStatusCode();
        var account = await _accounts.FindByExternalSubjectAsync(ExternalIdentity.Key(ExternalIdentity.Apple, "apple-sub-2"));
        Assert.Null(account!.Email);
    }

    [Fact]
    public async Task DeleteAccount_RemovesTheAccount()
    {
        var account = await _accounts.CreateAsync(
            ExternalIdentity.Key(ExternalIdentity.Google, "to-delete"), "deleteme", null);
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestTokens.MintAccount(account.Id, "deleteme"));

        var response = await _client.DeleteAsync("/me/account");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(await _accounts.GetAsync(account.Id));
    }

    [Fact]
    public async Task DeleteAccount_ForAGuestToken_IsForbidden()
    {
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestTokens.MintGuest("Guest Greg"));

        var response = await _client.DeleteAsync("/me/account");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Me_ForAGuestToken_ReportsTheGuestShape()
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.MintGuest("Guest Greg"));

        var me = await _client.GetFromJsonAsync<MeResponse>("/me");

        Assert.True(me!.IsGuest);
        Assert.Equal(Engine.Game.StartingChips, me.ChipBalance);
    }

    [Fact]
    public async Task Me_ForAnAccountToken_ReportsTheWalletBalance()
    {
        var account = await _accounts.CreateAsync(
            ExternalIdentity.Key(ExternalIdentity.Google, "google-sub-6"), "grace", null);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.MintAccount(account.Id, "grace"));

        var me = await _client.GetFromJsonAsync<MeResponse>("/me");

        Assert.False(me!.IsGuest);
        Assert.Equal("grace", me.Username);
        Assert.Equal(Account.StartingChips, me.ChipBalance);
    }
}
