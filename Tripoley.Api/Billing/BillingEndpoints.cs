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
    private const string AppleProvider = "apple_iap";
    private const string GoogleProvider = "play_billing";

    public static void MapBillingEndpoints(this IEndpointRouteBuilder app, string rateLimitPolicy)
    {
        app.MapPost("/billing/checkout", CreateCheckout).RequireAuthorization().RequireRateLimiting(rateLimitPolicy);
        app.MapPost("/billing/webhook", HandleWebhook).AllowAnonymous();
        app.MapPost("/billing/iap/apple", ValidateApplePurchase).RequireAuthorization().RequireRateLimiting(rateLimitPolicy);
        app.MapPost("/billing/iap/google", ValidateGooglePurchase).RequireAuthorization().RequireRateLimiting(rateLimitPolicy);
    }

    private static async Task<IResult> ValidateApplePurchase(AppleIapRequest request, ClaimsPrincipal user,
        IAppleReceiptValidator validator, ChipPurchaseFulfiller fulfiller, CancellationToken cancellationToken)
    {
        if (!user.TryGetAccountId(out Guid accountId)) return Results.StatusCode(StatusCodes.Status403Forbidden);
        if (!validator.IsConfigured) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

        ValidatedPurchase? validated = validator.Validate(request.SignedTransaction);
        return await FulfillValidatedAsync(validated, AppleProvider, accountId, fulfiller, cancellationToken);
    }

    private static async Task<IResult> ValidateGooglePurchase(GoogleIapRequest request, ClaimsPrincipal user,
        IGoogleReceiptValidator validator, ChipPurchaseFulfiller fulfiller, CancellationToken cancellationToken)
    {
        if (!user.TryGetAccountId(out Guid accountId)) return Results.StatusCode(StatusCodes.Status403Forbidden);
        if (!validator.IsConfigured) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);

        ValidatedPurchase? validated = await validator.ValidateAsync(request.ProductId, request.PurchaseToken, cancellationToken);
        return await FulfillValidatedAsync(validated, GoogleProvider, accountId, fulfiller, cancellationToken);
    }

    private static async Task<IResult> FulfillValidatedAsync(ValidatedPurchase? validated, string provider,
        Guid accountId, ChipPurchaseFulfiller fulfiller, CancellationToken cancellationToken)
    {
        if (validated is null) return Results.BadRequest(new { error = "Could not validate the purchase." });
        if (ChipPacks.Find(validated.ProductId) is not { } pack)
            return Results.BadRequest(new { error = "Unknown chip pack." });

        await fulfiller.FulfillAsync(new PaidPurchase(
            accountId, pack, provider, validated.TransactionId, pack.PriceCents, pack.Currency), cancellationToken);

        return Results.Ok(new IapPurchaseResponse(pack.Chips));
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

        string? signature = request.Headers["Stripe-Signature"];
        if (string.IsNullOrEmpty(signature))
        {
            logger.LogWarning("Rejected Stripe webhook: missing Stripe-Signature header.");
            return Results.BadRequest();
        }

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(body, signature,
                options.Value.WebhookSecret, throwOnApiVersionMismatch: false);
        }
        catch (StripeException exception)
        {
            logger.LogWarning(exception, "Rejected Stripe webhook: signature verification failed. Check Stripe__WebhookSecret matches the endpoint.");
            return Results.BadRequest();
        }

        logger.LogInformation("Received Stripe webhook {EventType} {EventId}.", stripeEvent.Type, stripeEvent.Id);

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

        try
        {
            await fulfiller.FulfillAsync(new PaidPurchase(
                accountId,
                pack,
                StripeProvider,
                session.Id,
                (int)(session.AmountTotal ?? pack.PriceCents),
                session.Currency ?? pack.Currency), cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception,
                "Failed to fulfil Stripe session {SessionId} for account {AccountId}; returning 500 so Stripe retries.",
                session.Id, accountId);
            throw;
        }
        return Results.Ok();
    }
}
