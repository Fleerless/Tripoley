using System.Threading.Channels;

namespace Tripoley.Api.Stats;

public sealed class OutcomeChannel
{
    private readonly Channel<AccountEvent> _channel = Channel.CreateUnbounded<AccountEvent>(
        new UnboundedChannelOptions { SingleReader = true });

    public ChannelReader<AccountEvent> Reader => _channel.Reader;

    public void Publish(IReadOnlyList<AccountEvent> events)
    {
        foreach (AccountEvent accountEvent in events)
            _channel.Writer.TryWrite(accountEvent);
    }
}
