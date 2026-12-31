namespace Tripoley.Data;

public sealed class ChipPurchase
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid AccountId { get; init; }
    public required string Provider { get; init; }
    public required string ProviderTransactionId { get; init; }
    public required string Sku { get; init; }
    public int Chips { get; init; }
    public int AmountCents { get; init; }
    public required string Currency { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
