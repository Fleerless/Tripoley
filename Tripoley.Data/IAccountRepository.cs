namespace Tripoley.Data;

public enum BuyInResult
{
    Success,
    InsufficientFunds,
    UnknownAccount,
}

public sealed record WithdrawAllResult(BuyInResult Status, IReadOnlyDictionary<Guid, int> Amounts);

public interface IAccountRepository
{
    Task<Account?> FindByExternalSubjectAsync(string externalSubject, CancellationToken cancellationToken = default);

    Task<Account?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Account> CreateAsync(string externalSubject, string username, string? email,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    Task<WithdrawAllResult> TryWithdrawAllAsync(IReadOnlyList<Guid> accountIds, int minimum,
        CancellationToken cancellationToken = default);

    Task CreditAsync(Guid id, int amount, CancellationToken cancellationToken = default);

    Task<bool> UpdateProfileAsync(Guid id, string username, string? avatarKey,
        CancellationToken cancellationToken = default);

    Task UpdateEmailAsync(Guid id, string? email, CancellationToken cancellationToken = default);
}
