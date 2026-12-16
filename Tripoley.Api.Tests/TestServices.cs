using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Tripoley.Api.Rooms;
using Tripoley.Data;

namespace Tripoley.Api.Tests;

// Dependencies for exercising the hub / bot driver over guest rooms, where no
// account-backed member exists so the database is never touched.
internal static class TestServices
{
    public static IAccountRepository NoAccounts() => Substitute.For<IAccountRepository>();

    public static WalletSettlementService Settlement() =>
        new(Substitute.For<IServiceScopeFactory>(), NullLogger<WalletSettlementService>.Instance);
}
