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

    private sealed class FakeAccounts : IAccountRepository
    {
        private readonly List<Account> _store = [];

        public Task<Account?> FindByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken = default) =>
            Task.FromResult(_store.FirstOrDefault(a => a.GoogleSubject == googleSubject));

        public Task<Account?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_store.FirstOrDefault(a => a.Id == id));

        public Task<Account> CreateAsync(string googleSubject, string username, string? email, CancellationToken cancellationToken = default)
        {
            if (_store.Any(a => string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase)))
                throw new DbUpdateException("duplicate username");

            var account = new Account
            {
                GoogleSubject = googleSubject,
                Username = username,
                Email = email,
                ChipBalance = Account.StartingChips,
            };
            _store.Add(account);
            return Task.FromResult(account);
        }

        public Task<WithdrawAllResult> TryWithdrawAllAsync(IReadOnlyList<Guid> accountIds, int minimum, CancellationToken cancellationToken = default) => Task.FromResult(new WithdrawAllResult(BuyInResult.Success, new Dictionary<Guid, int>()));
        public Task CreditAsync(Guid id, int amount, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class Factory(FakeGoogle google, FakeAccounts accounts) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting($"{JwtOptions.SectionName}:SigningKey", TestTokens.SigningKey);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IGoogleTokenValidator>();
                services.AddSingleton<IGoogleTokenValidator>(google);
                services.RemoveAll<IAccountRepository>();
                services.AddScoped<IAccountRepository>(_ => accounts);
            });
        }
    }

    private readonly FakeGoogle _google = new();
    private readonly FakeAccounts _accounts = new();
    private readonly Factory _factory;
    private readonly HttpClient _client;

    public AuthEndpointsTests()
    {
        _factory = new Factory(_google, _accounts);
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
        var response = await _client.PostAsJsonAsync("/auth/google", new GoogleRequest("bad"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Google_WithNoExistingAccount_AsksForAUsername()
    {
        _google.Identity = new GoogleIdentity("google-sub-1", "a@example.com", "Ada");

        var response = await _client.PostAsJsonAsync("/auth/google", new GoogleRequest("good"));

        var body = await response.Content.ReadFromJsonAsync<GoogleAuthResponse>();
        Assert.True(body!.NeedsUsername);
        Assert.Null(body.Token);
    }

    [Fact]
    public async Task Google_WithAnExistingAccount_IssuesAToken()
    {
        _google.Identity = new GoogleIdentity("google-sub-2", "a@example.com", "Ada");
        await _accounts.CreateAsync("google-sub-2", "ada", "a@example.com");

        var response = await _client.PostAsJsonAsync("/auth/google", new GoogleRequest("good"));

        var body = await response.Content.ReadFromJsonAsync<GoogleAuthResponse>();
        Assert.False(body!.NeedsUsername);
        Assert.False(string.IsNullOrWhiteSpace(body.Token));
    }

    [Fact]
    public async Task GoogleComplete_WithAnInvalidUsername_IsRejected()
    {
        _google.Identity = new GoogleIdentity("google-sub-3", null, null);

        var response = await _client.PostAsJsonAsync("/auth/google/complete", new GoogleCompleteRequest("good", "no"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GoogleComplete_CreatesTheAccountAndIssuesAToken()
    {
        _google.Identity = new GoogleIdentity("google-sub-4", "ada@example.com", "Ada");

        var response = await _client.PostAsJsonAsync("/auth/google/complete", new GoogleCompleteRequest("good", "ada_lovelace"));

        response.EnsureSuccessStatusCode();
        var session = await response.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.False(string.IsNullOrWhiteSpace(session!.Token));
        Assert.NotNull(await _accounts.FindByGoogleSubjectAsync("google-sub-4"));
    }

    [Fact]
    public async Task GoogleComplete_WithATakenUsername_IsAConflict()
    {
        _google.Identity = new GoogleIdentity("google-sub-5", null, null);
        await _accounts.CreateAsync("someone-else", "taken_name", null);

        var response = await _client.PostAsJsonAsync("/auth/google/complete", new GoogleCompleteRequest("good", "taken_name"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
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
        var account = await _accounts.CreateAsync("google-sub-6", "grace", null);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.MintAccount(account.Id, "grace"));

        var me = await _client.GetFromJsonAsync<MeResponse>("/me");

        Assert.False(me!.IsGuest);
        Assert.Equal("grace", me.Username);
        Assert.Equal(Account.StartingChips, me.ChipBalance);
    }
}
