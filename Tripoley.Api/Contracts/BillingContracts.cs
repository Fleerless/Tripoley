namespace Tripoley.Api.Contracts;

public sealed record CheckoutRequest(string Sku);

public sealed record CheckoutResponse(string ClientSecret);
