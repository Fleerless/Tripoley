namespace Tripoley.Api.Contracts;

public sealed record CheckoutRequest(string Sku);

public sealed record CheckoutResponse(string ClientSecret);

public sealed record AppleIapRequest(string SignedTransaction);

public sealed record GoogleIapRequest(string ProductId, string PurchaseToken);

public sealed record IapPurchaseResponse(int Chips);
