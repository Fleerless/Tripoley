using Google.Apis.AndroidPublisher.v3;
using Google.Apis.AndroidPublisher.v3.Data;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Microsoft.Extensions.Options;

namespace Tripoley.Api.Billing;

public sealed class GoogleReceiptValidator : IGoogleReceiptValidator
{
    private const int Purchased = 0;

    private readonly string packageName;
    private readonly AndroidPublisherService? service;

    public GoogleReceiptValidator(IOptions<IapOptions> options)
    {
        GoogleIapOptions google = options.Value.Google;
        packageName = google.PackageName;

        if (IsConfiguredFor(google))
        {
            GoogleCredential credential = CredentialFactory
                .FromJson<ServiceAccountCredential>(google.ServiceAccountJson)
                .ToGoogleCredential()
                .CreateScoped(AndroidPublisherService.Scope.Androidpublisher);
            service = new AndroidPublisherService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
            });
        }
    }

    public bool IsConfigured => service is not null;

    public async Task<ValidatedPurchase?> ValidateAsync(string productId, string purchaseToken,
        CancellationToken cancellationToken)
    {
        if (service is null) return null;

        ProductPurchase purchase = await service.Purchases.Products
            .Get(packageName, productId, purchaseToken)
            .ExecuteAsync(cancellationToken);

        if (purchase.PurchaseState != Purchased) return null;
        if (string.IsNullOrEmpty(purchase.OrderId)) return null;

        return new ValidatedPurchase(purchase.OrderId, productId);
    }

    private static bool IsConfiguredFor(GoogleIapOptions google) =>
        !string.IsNullOrWhiteSpace(google.PackageName) && !string.IsNullOrWhiteSpace(google.ServiceAccountJson);
}
