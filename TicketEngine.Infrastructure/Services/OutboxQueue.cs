using System.Threading.Channels;

namespace TicketEngine.Infrastructure.Services;

public sealed class OutboxQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>(
        new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    public ChannelReader<Guid> Reader => _channel.Reader;

    public bool TryEnqueue(Guid outboxMessageId)
    {
        if (outboxMessageId == Guid.Empty)
            return false;

        return _channel.Writer.TryWrite(outboxMessageId);
    }
}
