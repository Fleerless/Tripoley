using Microsoft.EntityFrameworkCore;
using Tripoley.Data;

namespace Tripoley.Api.Tests.Auth;

internal sealed class FakeAccounts : IAccountRepository
{
    private readonly List<Account> _store = [];

    public Task<Account?> FindByExternalSubjectAsync(string externalSubject, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.FirstOrDefault(a => a.ExternalSubject == externalSubject));

    public Task<Account?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_store.FirstOrDefault(a => a.Id == id));

    public Task<Account> CreateAsync(string externalSubject, string username, string? email, CancellationToken cancellationToken = default)
    {
        if (_store.Any(a => string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase)))
            throw new DbUpdateException("duplicate username");

        var account = new Account
        {
            ExternalSubject = externalSubject,
            Username = username,
            Email = email,
            ChipBalance = Account.StartingChips,
        };
        _store.Add(account);
        return Task.FromResult(account);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        int removed = _store.RemoveAll(a => a.Id == id);
        return Task.FromResult(removed > 0);
    }

    public Task<WithdrawAllResult> TryWithdrawAllAsync(IReadOnlyList<Guid> accountIds, int minimum, CancellationToken cancellationToken = default) => Task.FromResult(new WithdrawAllResult(BuyInResult.Success, new Dictionary<Guid, int>()));
    public Task CreditAsync(Guid id, int amount, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task<bool> UpdateProfileAsync(Guid id, string username, string? avatarKey, CancellationToken cancellationToken = default)
    {
        var account = _store.FirstOrDefault(a => a.Id == id);
        if (account is null) return Task.FromResult(false);

        if (_store.Any(a => a.Id != id && string.Equals(a.Username, username, StringComparison.OrdinalIgnoreCase)))
            throw new DbUpdateException("duplicate username");

        account.Username = username;
        account.AvatarKey = avatarKey;
        return Task.FromResult(true);
    }

    public Task UpdateEmailAsync(Guid id, string? email, CancellationToken cancellationToken = default)
    {
        var account = _store.FirstOrDefault(a => a.Id == id);
        if (account is not null) account.Email = email;
        return Task.CompletedTask;
    }
}
