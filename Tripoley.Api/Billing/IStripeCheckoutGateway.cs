namespace Tripoley.Api.Billing;

public interface IStripeCheckoutGateway
{
    Task<string> CreateEmbeddedSessionAsync(Guid accountId, ChipPack pack, CancellationToken cancellationToken);
}
