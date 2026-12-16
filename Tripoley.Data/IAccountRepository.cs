namespace Tripoley.Data;

public enum BuyInResult
{
    Success,
    InsufficientFunds,
    UnknownAccount,
}

public interface IAccountRepository
{
    Task<Account?> FindByGoogleSubjectAsync(string googleSubject, CancellationToken cancellationToken = default);

    Task<Account?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Account> CreateAsync(string googleSubject, string username, string? email,
        CancellationToken cancellationToken = default);

    Task<BuyInResult> TryBuyInAsync(IReadOnlyList<Guid> accountIds, int amount,
        CancellationToken cancellationToken = default);

    Task CreditAsync(Guid id, int amount, CancellationToken cancellationToken = default);
}
