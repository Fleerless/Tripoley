using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tripoley.Api.Auth;
using Tripoley.Api.Billing;
using Tripoley.Api.Contracts;
using Tripoley.Api.Tests.Auth;
using Tripoley.Data;

namespace Tripoley.Api.Tests.Billing;

public sealed class BillingEndpointsTests : IDisposable
{
    private const string WebhookSecret = "whsec_test_secret";

    private sealed class FakeGateway : IStripeCheckoutGateway
    {
        public (Guid AccountId, ChipPack Pack)? Last { get; private set; }

        public Task<string> CreateEmbeddedSessionAsync(Guid accountId, ChipPack pack, CancellationToken cancellationToken)
        {
            Last = (accountId, pack);
            return Task.FromResult("cs_secret_123");
        }
    }

    private sealed class FakePurchases : IChipPurchaseRepository
    {
        public List<(ChipPurchase Purchase, bool CreditWallet)> Recorded { get; } = [];
        public bool Throw { get; set; }

        public Task<bool> ExistsAsync(string provider, string providerTransactionId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Recorded.Any(r => r.Purchase.Provider == provider && r.Purchase.ProviderTransactionId == providerTransactionId));

        public Task<bool> TryRecordAsync(ChipPurchase purchase, bool creditWallet, CancellationToken cancellationToken = default)
        {
            if (Throw) throw new InvalidOperationException("database down");
            Recorded.Add((purchase, creditWallet));
            return Task.FromResult(true);
        }
    }

    private sealed class FakeAppleValidator : IAppleReceiptValidator
    {
        public bool IsConfigured { get; init; } = true;
        public ValidatedPurchase? Result { get; init; }

        public ValidatedPurchase? Validate(string signedTransaction) => Result;
    }

    private sealed class FakeGoogleValidator : IGoogleReceiptValidator
    {
        public bool IsConfigured { get; init; } = true;
        public ValidatedPurchase? Result { get; init; }

        public Task<ValidatedPurchase?> ValidateAsync(string productId, string purchaseToken, CancellationToken cancellationToken) =>
            Task.FromResult(Result);
    }

    private sealed class Factory(
        FakeGateway gateway, FakePurchases purchases, string secretKey,
        IAppleReceiptValidator? apple, IGoogleReceiptValidator? google) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting($"{JwtOptions.SectionName}:SigningKey", TestTokens.SigningKey);
            builder.UseSetting($"{StripeOptions.SectionName}:SecretKey", secretKey);
            builder.UseSetting($"{StripeOptions.SectionName}:WebhookSecret", WebhookSecret);
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IStripeCheckoutGateway>();
                services.AddSingleton<IStripeCheckoutGateway>(gateway);
                services.RemoveAll<IChipPurchaseRepository>();
                services.AddScoped<IChipPurchaseRepository>(_ => purchases);
                if (apple is not null)
                {
                    services.RemoveAll<IAppleReceiptValidator>();
                    services.AddSingleton(apple);
                }
                if (google is not null)
                {
                    services.RemoveAll<IGoogleReceiptValidator>();
                    services.AddSingleton(google);
                }
            });
        }
    }

    private readonly FakeGateway _gateway = new();
    private readonly FakePurchases _purchases = new();
    private readonly Guid _accountId = Guid.NewGuid();
    private Factory? _factory;
    private HttpClient? _client;

    private HttpClient Client(string secretKey = "sk_test_123",
        IAppleReceiptValidator? apple = null, IGoogleReceiptValidator? google = null)
    {
        _factory = new Factory(_gateway, _purchases, secretKey, apple, google);
        _client = _factory.CreateClient();
        return _client;
    }

    public void Dispose()
    {
        _client?.Dispose();
        _factory?.Dispose();
    }

    private HttpClient SignedInClient(string secretKey = "sk_test_123",
        IAppleReceiptValidator? apple = null, IGoogleReceiptValidator? google = null)
    {
        var client = Client(secretKey, apple, google);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", TestTokens.MintAccount(_accountId, "grace"));
        return client;
    }

    [Fact]
    public async Task Checkout_ForAGuest_IsForbidden()
    {
        var client = Client();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.MintGuest("Greg"));

        var response = await client.PostAsJsonAsync("/billing/checkout", new CheckoutRequest("chips_100"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Checkout_WithAnUnknownSku_IsABadRequest()
    {
        var response = await SignedInClient().PostAsJsonAsync("/billing/checkout", new CheckoutRequest("chips_999999"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Null(_gateway.Last);
    }

    [Fact]
    public async Task Checkout_WhenStripeIsNotConfigured_IsServiceUnavailable()
    {
        var response = await SignedInClient(secretKey: "").PostAsJsonAsync("/billing/checkout", new CheckoutRequest("chips_100"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Checkout_ForAKnownPack_ReturnsTheClientSecretForThatAccountAndPack()
    {
        var response = await SignedInClient().PostAsJsonAsync("/billing/checkout", new CheckoutRequest("chips_1000"));

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<CheckoutResponse>();
        Assert.Equal("cs_secret_123", body!.ClientSecret);
        Assert.Equal(_accountId, _gateway.Last!.Value.AccountId);
        Assert.Equal(1000, _gateway.Last.Value.Pack.Chips);
        Assert.Equal(499, _gateway.Last.Value.Pack.PriceCents);
    }

    [Fact]
    public async Task Webhook_WithABadSignature_IsABadRequest()
    {
        var response = await PostWebhook(Client(), PaidSessionEvent("cs_1", _accountId, "chips_100"), signature: "t=1,v1=deadbeef");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_purchases.Recorded);
    }

    [Fact]
    public async Task Webhook_WithNoSignatureHeader_IsABadRequest()
    {
        var content = new StringContent(PaidSessionEvent("cs_1", _accountId, "chips_100"), Encoding.UTF8, "application/json");
        var request = new HttpRequestMessage(HttpMethod.Post, "/billing/webhook") { Content = content };

        var response = await Client().SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_purchases.Recorded);
    }

    [Fact]
    public async Task Webhook_ForAPaidSession_CreditsTheWalletOnceEvenWhenDeliveredTwice()
    {
        var client = Client();
        string payload = PaidSessionEvent("cs_1", _accountId, "chips_1000");

        Assert.Equal(HttpStatusCode.OK, (await PostWebhook(client, payload)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await PostWebhook(client, payload)).StatusCode);

        var (purchase, creditWallet) = Assert.Single(_purchases.Recorded);
        Assert.Equal(_accountId, purchase.AccountId);
        Assert.Equal("cs_1", purchase.ProviderTransactionId);
        Assert.Equal(1000, purchase.Chips);
        Assert.True(creditWallet);
    }

    [Fact]
    public async Task Webhook_ForAnUnpaidSession_IsIgnored()
    {
        string payload = PaidSessionEvent("cs_1", _accountId, "chips_100", paymentStatus: "unpaid");

        Assert.Equal(HttpStatusCode.OK, (await PostWebhook(Client(), payload)).StatusCode);
        Assert.Empty(_purchases.Recorded);
    }

    [Fact]
    public async Task Webhook_ForAnUnknownSkuOrMissingMetadata_IsIgnored()
    {
        var client = Client();

        await PostWebhook(client, PaidSessionEvent("cs_1", _accountId, "chips_999999"));
        await PostWebhook(client, PaidSessionEvent("cs_2", _accountId, "chips_100", metadata: "{}"));

        Assert.Empty(_purchases.Recorded);
    }

    [Fact]
    public async Task Webhook_ForAnUnrelatedEventType_IsIgnored()
    {
        string payload = PaidSessionEvent("cs_1", _accountId, "chips_100", type: "customer.created");

        Assert.Equal(HttpStatusCode.OK, (await PostWebhook(Client(), payload)).StatusCode);
        Assert.Empty(_purchases.Recorded);
    }

    [Fact]
    public async Task Webhook_WhenFulfillmentFails_DoesNotSwallowTheErrorSoStripeRetries()
    {
        _purchases.Throw = true;
        var client = Client();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            PostWebhook(client, PaidSessionEvent("cs_1", _accountId, "chips_100")));
    }

    [Fact]
    public async Task AppleIap_ForAGuest_IsForbidden()
    {
        var client = Client(apple: new FakeAppleValidator { Result = new ValidatedPurchase("txn_1", "chips_100") });
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.MintGuest("Greg"));

        var response = await client.PostAsJsonAsync("/billing/iap/apple", new AppleIapRequest("signed"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Empty(_purchases.Recorded);
    }

    [Fact]
    public async Task AppleIap_WhenNotConfigured_IsServiceUnavailable()
    {
        var response = await SignedInClient().PostAsJsonAsync("/billing/iap/apple", new AppleIapRequest("signed"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task AppleIap_WithAnInvalidReceipt_IsABadRequest()
    {
        var client = SignedInClient(apple: new FakeAppleValidator { Result = null });

        var response = await client.PostAsJsonAsync("/billing/iap/apple", new AppleIapRequest("forged"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_purchases.Recorded);
    }

    [Fact]
    public async Task AppleIap_ForAnUnknownProduct_IsABadRequest()
    {
        var client = SignedInClient(apple: new FakeAppleValidator { Result = new ValidatedPurchase("txn_1", "chips_999999") });

        var response = await client.PostAsJsonAsync("/billing/iap/apple", new AppleIapRequest("signed"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_purchases.Recorded);
    }

    [Fact]
    public async Task AppleIap_ForAGenuinePurchase_CreditsOnceEvenWhenDeliveredTwice()
    {
        var client = SignedInClient(apple: new FakeAppleValidator { Result = new ValidatedPurchase("txn_1", "chips_1000") });

        var first = await client.PostAsJsonAsync("/billing/iap/apple", new AppleIapRequest("signed"));
        var second = await client.PostAsJsonAsync("/billing/iap/apple", new AppleIapRequest("signed"));

        first.EnsureSuccessStatusCode();
        Assert.Equal(1000, (await first.Content.ReadFromJsonAsync<IapPurchaseResponse>())!.Chips);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        var (purchase, creditWallet) = Assert.Single(_purchases.Recorded);
        Assert.Equal("apple_iap", purchase.Provider);
        Assert.Equal("txn_1", purchase.ProviderTransactionId);
        Assert.Equal(1000, purchase.Chips);
        Assert.True(creditWallet);
    }

    [Fact]
    public async Task GoogleIap_WhenNotConfigured_IsServiceUnavailable()
    {
        var response = await SignedInClient().PostAsJsonAsync("/billing/iap/google",
            new GoogleIapRequest("chips_100", "token"));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task GoogleIap_ForAGenuinePurchase_CreditsTheWallet()
    {
        var client = SignedInClient(google: new FakeGoogleValidator { Result = new ValidatedPurchase("order_1", "chips_100") });

        var response = await client.PostAsJsonAsync("/billing/iap/google", new GoogleIapRequest("chips_100", "token"));

        response.EnsureSuccessStatusCode();
        var (purchase, _) = Assert.Single(_purchases.Recorded);
        Assert.Equal("play_billing", purchase.Provider);
        Assert.Equal("order_1", purchase.ProviderTransactionId);
        Assert.Equal(100, purchase.Chips);
    }

    private static string PaidSessionEvent(string sessionId, Guid accountId, string sku,
        string paymentStatus = "paid", string type = "checkout.session.completed", string? metadata = null)
    {
        metadata ??= $$"""{"accountId":"{{accountId}}","sku":"{{sku}}"}""";
        return $$"""
            {
              "id": "evt_1",
              "object": "event",
              "api_version": "2020-01-01",
              "type": "{{type}}",
              "data": {
                "object": {
                  "id": "{{sessionId}}",
                  "object": "checkout.session",
                  "payment_status": "{{paymentStatus}}",
                  "amount_total": 499,
                  "currency": "usd",
                  "metadata": {{metadata}}
                }
              }
            }
            """;
    }

    private static async Task<HttpResponseMessage> PostWebhook(HttpClient client, string payload, string? signature = null)
    {
        var content = new StringContent(payload, Encoding.UTF8, "application/json");
        var request = new HttpRequestMessage(HttpMethod.Post, "/billing/webhook") { Content = content };
        request.Headers.Add("Stripe-Signature", signature ?? Sign(payload));
        return await client.SendAsync(request);
    }

    private static string Sign(string payload)
    {
        string timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        byte[] hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(WebhookSecret), Encoding.UTF8.GetBytes($"{timestamp}.{payload}"));
        return $"t={timestamp},v1={Convert.ToHexStringLower(hash)}";
    }
}
