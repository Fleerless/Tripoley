namespace Tripoley.Api.Contracts;

public sealed record GuestRequest(string? DisplayName);

public sealed record GoogleRequest(string IdToken);

public sealed record GoogleCompleteRequest(string IdToken, string Username);

public sealed record SessionResponse(string Token);

public sealed record GoogleAuthResponse(bool NeedsUsername, string? Token);

public sealed record MeResponse(string Username, int ChipBalance, bool IsGuest);
