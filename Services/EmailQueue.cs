using System.Threading.Channels;
using Task_5.Models;

namespace Task_5.Services;

public sealed class EmailQueue
{
    private readonly Channel<EmailMessage> _channel = Channel.CreateUnbounded<EmailMessage>();

    public void Enqueue(EmailMessage message) => _channel.Writer.TryWrite(message);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken cancellationToken)
    => _channel.Reader.ReadAllAsync(cancellationToken);
}