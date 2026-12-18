
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Tripoley.Api.Auth;
using Tripoley.Api.Bots;
using Tripoley.Api.Contracts;
using Tripoley.Api.Hubs;
using Tripoley.Api.Observability;
using Tripoley.Api.Rooms;
using Tripoley.Data;
using Tripoley.Engine;

const string ClientCorsPolicy = "client";
const string GameHubPath = "/hubs/gamehub";

var builder = WebApplication.CreateBuilder(args);

var appVersion = builder.Configuration["APP_VERSION"] ?? "dev";

builder.WebHost.UseSentry(options =>
{
    options.Dsn = builder.Configuration["Sentry:Dsn"] ?? string.Empty;
    options.Environment = builder.Environment.EnvironmentName;
    options.Release = appVersion;
    options.SendDefaultPii = false;
    options.SetBeforeSend(sentryEvent =>
    {
        if (sentryEvent.Request.Url is { Length: > 0 } url)
            sentryEvent.Request.Url = RedactAccessToken(url);
        if (sentryEvent.Request.QueryString is { Length: > 0 } query)
            sentryEvent.Request.QueryString = RedactAccessToken(query);
        return sentryEvent;
    });
});

builder.AddObservability(appVersion);

builder.Services.AddSignalR(options =>
    {
        options.AddFilter<SentryHubFilter>();
        options.AddFilter<ObservabilityHubFilter>();
    })
    .AddJsonProtocol(options =>
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TripoleyTelemetry>();

builder.Services.AddDbContext<TripoleyDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Tripoley"),
        npgsql => npgsql.EnableRetryOnFailure()));
builder.Services.AddScoped<IAccountRepository, EfAccountRepository>();

builder.Services.AddHealthChecks()
    .AddDbContextCheck<TripoleyDbContext>("database", tags: ["ready"]);
// Bound the probe so readiness fails fast with a 503 instead of hanging on the
// connection retry strategy (EnableRetryOnFailure) when the database is down.
builder.Services.Configure<HealthCheckServiceOptions>(options =>
{
    foreach (var registration in options.Registrations)
        registration.Timeout = TimeSpan.FromSeconds(5);
});

builder.Services.AddSingleton<IRoomRegistry, InMemoryRoomRegistry>();
builder.Services.AddSingleton<WalletSettlementService>();
builder.Services.AddHostedService<IdleRoomSweeper>();
builder.Services.AddHostedService<PokerConfirmSweeper>();
builder.Services.AddHostedService<AnteSweeper>();
builder.Services.AddHostedService<DealTransitionSweeper>();
builder.Services.AddHostedService<BotDriver>();

var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
builder.Services.AddOptions<JwtOptions>()
    .Bind(jwtSection)
    .Validate(options => Encoding.UTF8.GetByteCount(options.SigningKey) >= 32,
        "Jwt:SigningKey must be at least 256 bits (32 bytes).")
    .ValidateOnStart();

var jwtOptions = jwtSection.Get<JwtOptions>() ?? new JwtOptions();
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey));

builder.Services.AddSingleton(sp =>
    new SessionTokenIssuer(signingKey, sp.GetRequiredService<IOptions<JwtOptions>>(), sp.GetRequiredService<TimeProvider>()));

builder.Services.AddOptions<GoogleOptions>().Bind(builder.Configuration.GetSection(GoogleOptions.SectionName));
builder.Services.AddSingleton<IGoogleTokenValidator, GoogleTokenValidator>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                string? accessToken = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(accessToken)
                    && context.HttpContext.Request.Path.StartsWithSegments(GameHubPath))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            },
        };
    });
builder.Services.AddAuthorization();

const string SessionMintPolicy = "session-mint";
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(SessionMintPolicy, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5173"];

builder.Services.AddCors(options =>
    options.AddPolicy(ClientCorsPolicy, policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

var app = builder.Build();
app.Services.GetRequiredService<TripoleyTelemetry>();

if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    try
    {
        scope.ServiceProvider.GetRequiredService<TripoleyDbContext>().Database.Migrate();
    }
    catch (Exception exception)
    {
        // Guest play has no database dependency, so a DB outage degrades the app
        // to guest-only rather than failing to boot. Account and wallet features
        // stay unavailable until a healthy restart reruns migrations.
        app.Logger.LogError(exception,
            "Startup database migration failed; starting in guest-only degraded mode.");
    }
}

app.UseCors(ClientCorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/", () => "Tripoley API is healthy.");
app.MapGet("/version", () => appVersion);

// Liveness: process is up; runs no checks so a database outage does not take
// down guest play (which has no database dependency).
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });
// Readiness: includes the database, so the deploy smoke check catches a
// misconfigured or unreachable database before the web client goes out.
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = registration => registration.Tags.Contains("ready") });

app.MapPost("/auth/guest", (GuestRequest request, SessionTokenIssuer issuer) =>
{
    var name = (request.DisplayName ?? string.Empty).Trim();
    if (name.Length == 0) name = "Guest";
    if (name.Length > UsernameRules.MaxLength) name = name[..UsernameRules.MaxLength];
    return Results.Ok(new SessionResponse(issuer.Issue(Guid.NewGuid().ToString(), name, isGuest: true)));
}).RequireRateLimiting(SessionMintPolicy);

app.MapPost("/auth/google", async (GoogleRequest request, IGoogleTokenValidator validator,
    IAccountRepository accounts, SessionTokenIssuer issuer, CancellationToken cancellationToken) =>
{
    var identity = await validator.ValidateAsync(request.IdToken, cancellationToken);
    if (identity is null) return Results.Unauthorized();

    var account = await accounts.FindByGoogleSubjectAsync(identity.Subject, cancellationToken);
    if (account is null) return Results.Ok(new GoogleAuthResponse(NeedsUsername: true, Token: null));

    var token = issuer.Issue(account.Id.ToString(), account.Username, isGuest: false);
    return Results.Ok(new GoogleAuthResponse(NeedsUsername: false, Token: token));
}).RequireRateLimiting(SessionMintPolicy);

app.MapPost("/auth/google/complete", async (GoogleCompleteRequest request, IGoogleTokenValidator validator,
    IAccountRepository accounts, SessionTokenIssuer issuer, CancellationToken cancellationToken) =>
{
    var identity = await validator.ValidateAsync(request.IdToken, cancellationToken);
    if (identity is null) return Results.Unauthorized();

    if (!UsernameRules.TryNormalize(request.Username, out var username, out var error))
        return Results.BadRequest(new { error });

    var existing = await accounts.FindByGoogleSubjectAsync(identity.Subject, cancellationToken);
    if (existing is not null)
        return Results.Ok(new SessionResponse(issuer.Issue(existing.Id.ToString(), existing.Username, isGuest: false)));

    try
    {
        var account = await accounts.CreateAsync(identity.Subject, username, identity.Email, cancellationToken);
        return Results.Ok(new SessionResponse(issuer.Issue(account.Id.ToString(), account.Username, isGuest: false)));
    }
    catch (DbUpdateException)
    {
        var raced = await accounts.FindByGoogleSubjectAsync(identity.Subject, cancellationToken);
        if (raced is not null)
            return Results.Ok(new SessionResponse(issuer.Issue(raced.Id.ToString(), raced.Username, isGuest: false)));
        return Results.Conflict(new { error = "That username is taken." });
    }
}).RequireRateLimiting(SessionMintPolicy);

app.MapGet("/me", async (ClaimsPrincipal user, IAccountRepository accounts, CancellationToken cancellationToken) =>
{
    var displayName = user.FindFirstValue(SessionClaims.DisplayName) ?? "Guest";
    Guid accountId = Guid.Empty;
    var isAccount = user.FindFirstValue(SessionClaims.AccountType) == SessionClaims.Account
        && Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out accountId);

    if (isAccount && await accounts.GetAsync(accountId, cancellationToken) is { } account)
        return Results.Ok(new MeResponse(account.Username, account.ChipBalance, IsGuest: false));

    return Results.Ok(new MeResponse(displayName, Game.StartingChips, IsGuest: true));
}).RequireAuthorization();

app.MapHub<GameHub>(GameHubPath);

app.Run();

static string RedactAccessToken(string value) =>
    Regex.Replace(value, "access_token=[^&]*", "access_token=[Filtered]", RegexOptions.IgnoreCase);

public partial class Program;
