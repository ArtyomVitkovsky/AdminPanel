using System.Threading.Channels;
using Task_5.Models;

namespace Task_5.Services;

// Important: the channel decouples the HTTP request from SMTP latency.
// Note: Channel<T> is thread-safe and part of the BCL.
// Nota bene: registered as a singleton and shared between controllers and the background service.
public sealed class EmailQueue
{
    private readonly Channel<EmailMessage> _channel = Channel.CreateUnbounded<EmailMessage>();

    // Note: TryWrite never blocks the request thread.
    public void Enqueue(EmailMessage message) => _channel.Writer.TryWrite(message);

    public IAsyncEnumerable<EmailMessage> ReadAllAsync(CancellationToken cancellationToken)
    => _channel.Reader.ReadAllAsync(cancellationToken);
}