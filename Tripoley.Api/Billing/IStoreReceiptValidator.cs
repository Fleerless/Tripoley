namespace Tripoley.Api.Billing;

public sealed record ValidatedPurchase(string TransactionId, string ProductId);

public interface IAppleReceiptValidator
{
    bool IsConfigured { get; }
    ValidatedPurchase? Validate(string signedTransaction);
}

public interface IGoogleReceiptValidator
{
    bool IsConfigured { get; }
    Task<ValidatedPurchase?> ValidateAsync(string productId, string purchaseToken, CancellationToken cancellationToken);
}
