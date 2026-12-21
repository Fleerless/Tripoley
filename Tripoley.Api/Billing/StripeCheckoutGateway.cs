using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace Tripoley.Api.Billing;

public sealed class StripeCheckoutGateway(IOptions<StripeOptions> options) : IStripeCheckoutGateway
{
    public const string AccountIdMetadataKey = "accountId";
    public const string SkuMetadataKey = "sku";

    public async Task<string> CreateEmbeddedSessionAsync(Guid accountId, ChipPack pack, CancellationToken cancellationToken)
    {
        var service = new SessionService(new StripeClient(options.Value.SecretKey));
        Session session = await service.CreateAsync(new SessionCreateOptions
        {
            UiMode = "embedded_page",
            Mode = "payment",
            RedirectOnCompletion = "never",
            ClientReferenceId = accountId.ToString(),
            Metadata = new Dictionary<string, string>
            {
                [AccountIdMetadataKey] = accountId.ToString(),
                [SkuMetadataKey] = pack.Sku,
            },
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Quantity = 1,
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = pack.Currency,
                        UnitAmount = pack.PriceCents,
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = $"{pack.Chips:N0} Tripoley chips",
                        },
                    },
                },
            ],
        }, cancellationToken: cancellationToken);

        return session.ClientSecret;
    }
}
