namespace Tripoley.Api.Billing;

public sealed record ChipPack(string Sku, int Chips, int PriceCents, string Currency = "usd");

public static class ChipPacks
{
    public static readonly IReadOnlyList<ChipPack> All =
    [
        new("chips_100", 100, 99),
        new("chips_1000", 1000, 499),
    ];

    public static ChipPack? Find(string? sku) => All.FirstOrDefault(pack => pack.Sku == sku);
}
