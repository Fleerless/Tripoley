using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tripoley.Api.Auth;
using Tripoley.Api.Contracts;
using Tripoley.Api.Rooms;
using Tripoley.Data;

namespace Tripoley.Api.Tests.Auth;

public sealed class ProfileEndpointsTests : IDisposable
{
    private sealed class FakeStats(Func<Guid, Task<AccountProfile?>> get) : IAccountStatsRepository
    {
        public Task<AccountProfile?> GetProfileAsync(Guid accountId, CancellationToken cancellationToken = default) => get(accountId);

        public Task ApplyAsync(Guid accountId, StatsDelta delta, IReadOnlyCollection<AchievementType> unlocked,
            CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class Factory(FakeAccounts accounts, IAccountStatsRepository stats) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting($"{JwtOptions.SectionName}:SigningKey", TestTokens.SigningKey);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IAccountRepository>();
                services.AddScoped<IAccountRepository>(_ => accounts);
                services.RemoveAll<IAccountStatsRepository>();
                services.AddScoped(_ => stats);
            });
        }
    }

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private readonly FakeAccounts _accounts = new();
    private readonly Factory _factory;
    private readonly HttpClient _client;

    public ProfileEndpointsTests()
    {
        _factory = new Factory(_accounts, new FakeStats(async id =>
        {
            var account = await _accounts.GetAsync(id);
            return account is null
                ? null
                : new AccountProfile(account, new AccountStats { AccountId = id, GamesPlayed = 3 },
                    [new AccountAchievement { AccountId = id, Type = AchievementType.PokerPot25, UnlockedAt = DateTimeOffset.UnixEpoch }]);
        }));
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private async Task<Account> SignInAs(string username)
    {
        var account = await _accounts.CreateAsync($"sub-{username}", username, $"{username}@example.com");
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.MintAccount(account.Id, username));
        return account;
    }

    [Fact]
    public async Task GetProfile_Anonymous_IsUnauthorized()
    {
        var response = await _client.GetAsync("/me/profile");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetProfile_ForAGuest_IsForbidden()
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.MintGuest("Guest Greg"));

        var response = await _client.GetAsync("/me/profile");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetProfile_ForAnAccount_ReturnsStatsAndEveryAchievementWithItsUnlockState()
    {
        await SignInAs("grace");

        var profile = await _client.GetFromJsonAsync<ProfileResponse>("/me/profile", JsonOptions);

        Assert.Equal("grace", profile!.Username);
        Assert.Equal("grace@example.com", profile.Email);
        Assert.Equal(3, profile.GamesPlayed);
        Assert.Equal(Enum.GetValues<AchievementType>().Length, profile.Achievements.Count);
        Assert.Equal([AchievementType.PokerPot25], profile.Achievements.Where(a => a.Unlocked).Select(a => a.Type));
    }

    [Fact]
    public async Task PutProfile_UpdatesTheNameAndAvatarAndReissuesAToken()
    {
        var account = await SignInAs("grace");

        var response = await _client.PutAsJsonAsync("/me/profile", new UpdateProfileRequest("Grace_H", "neon-cat"));

        response.EnsureSuccessStatusCode();
        var session = await response.Content.ReadFromJsonAsync<SessionResponse>();
        Assert.False(string.IsNullOrWhiteSpace(session!.Token));
        var stored = await _accounts.GetAsync(account.Id);
        Assert.Equal("Grace_H", stored!.Username);
        Assert.Equal("neon-cat", stored.AvatarKey);
    }

    [Fact]
    public async Task PutProfile_ForAGuest_IsForbidden()
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.MintGuest("Guest Greg"));

        var response = await _client.PutAsJsonAsync("/me/profile", new UpdateProfileRequest("Valid_Name", null));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("no", null)]
    [InlineData("Valid_Name", "not-a-real-avatar")]
    public async Task PutProfile_WithAnInvalidUsernameOrUnknownAvatar_IsRejected(string username, string? avatar)
    {
        await SignInAs("grace");

        var response = await _client.PutAsJsonAsync("/me/profile", new UpdateProfileRequest(username, avatar));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PutProfile_ToATakenUsername_IsAConflict()
    {
        await _accounts.CreateAsync("sub-other", "taken_name", null);
        await SignInAs("grace");

        var response = await _client.PutAsJsonAsync("/me/profile", new UpdateProfileRequest("TAKEN_NAME", null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task PutProfile_WhileSeatedInARoom_IsAConflict()
    {
        var account = await SignInAs("grace");
        _factory.Services.GetRequiredService<IRoomRegistry>().Create().AddMember(account.Id.ToString(), "grace", account.Id);

        var response = await _client.PutAsJsonAsync("/me/profile", new UpdateProfileRequest("Grace_H", null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
