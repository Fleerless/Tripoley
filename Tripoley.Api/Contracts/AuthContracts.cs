namespace Tripoley.Api.Contracts;

public sealed record GuestRequest(string? DisplayName);

public sealed record OAuthRequest(string IdToken);

public sealed record OAuthCompleteRequest(string IdToken, string Username);

public sealed record SessionResponse(string Token);

public sealed record OAuthAuthResponse(bool NeedsUsername, string? Token);

public sealed record MeResponse(string Username, int ChipBalance, bool IsGuest);
