using System.Security.Claims;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using Tripoley.Api.Auth;
using Tripoley.Api.Contracts;

namespace Tripoley.Api.Billing;

public static class BillingEndpoints
{
    private const string StripeProvider = "stripe";

    public static void MapBillingEndpoints(this IEndpointRouteBuilder app, string rateLimitPolicy)
    {
        app.MapPost("/billing/checkout", CreateCheckout).RequireAuthorization().RequireRateLimiting(rateLimitPolicy);
        app.MapPost("/billing/webhook", HandleWebhook).AllowAnonymous();
    }

    private static async Task<IResult> CreateCheckout(CheckoutRequest request, ClaimsPrincipal user,
        IStripeCheckoutGateway gateway, IOptions<StripeOptions> options, CancellationToken cancellationToken)
    {
        if (!user.TryGetAccountId(out Guid accountId)) return Results.StatusCode(StatusCodes.Status403Forbidden);

        ChipPack? pack = ChipPacks.Find(request.Sku);
        if (pack is null) return Results.BadRequest(new { error = "Unknown chip pack." });

        if (string.IsNullOrEmpty(options.Value.SecretKey)) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

        string clientSecret = await gateway.CreateEmbeddedSessionAsync(accountId, pack, cancellationToken);
        return Results.Ok(new CheckoutResponse(clientSecret));
    }

    private static async Task<IResult> HandleWebhook(HttpRequest request, IOptions<StripeOptions> options,
        ChipPurchaseFulfiller fulfiller, ILogger<ChipPurchaseFulfiller> logger, CancellationToken cancellationToken)
    {
        string body;
        using (var reader = new StreamReader(request.Body))
            body = await reader.ReadToEndAsync(cancellationToken);

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(body, request.Headers["Stripe-Signature"],
                options.Value.WebhookSecret, throwOnApiVersionMismatch: false);
        }
        catch (StripeException)
        {
            return Results.BadRequest();
        }

        if (stripeEvent.Type is not (EventTypes.CheckoutSessionCompleted or EventTypes.CheckoutSessionAsyncPaymentSucceeded)
            || stripeEvent.Data.Object is not Session session
            || session.PaymentStatus != "paid")
            return Results.Ok();

        if (!session.Metadata.TryGetValue(StripeCheckoutGateway.AccountIdMetadataKey, out string? accountText)
            || !Guid.TryParse(accountText, out Guid accountId)
            || !session.Metadata.TryGetValue(StripeCheckoutGateway.SkuMetadataKey, out string? sku)
            || ChipPacks.Find(sku) is not { } pack)
        {
            logger.LogWarning("Ignoring paid Stripe session {SessionId} with unusable metadata.", session.Id);
            return Results.Ok();
        }

        await fulfiller.FulfillAsync(new PaidPurchase(
            accountId,
            pack,
            StripeProvider,
            session.Id,
            (int)(session.AmountTotal ?? pack.PriceCents),
            session.Currency ?? pack.Currency), cancellationToken);
        return Results.Ok();
    }
}
