using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using Task_5.Models;
using Task_5.Services;

public sealed class EmailBackgroundService : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly EmailOptions _options;
    private readonly ILogger<EmailBackgroundService> _logger;

    public EmailBackgroundService(
        EmailQueue queue,
        IOptions<EmailOptions> options,
        ILogger<EmailBackgroundService> logger)
    {
        _queue = queue;
        _options = options.Value;
        _logger = logger;
    }


    // Important: emails are sent outside the HTTP request, so registration is not delayed by SMTP.
    // Note: errors are logged and never stop the background service.
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                await SendAsync(message, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {To}", message.To);
                _logger.LogWarning("Email content for {To}: {Body}", message.To, message.TextBody);
            }
        }
    }

    // Note: uses Gmail SMTP over STARTTLS (port 587).
    // Nota bene: if credentials are not configured, the email body is written to the log for local testing.
    private async Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.Address) || string.IsNullOrWhiteSpace(_options.AppPassword))
        {
            _logger.LogWarning(
                "Email credentials are not configured. Skipping send to {To}. Subject: {Subject}. Body: {Body}",
                message.To, message.Subject, message.TextBody);

            return;
        }

        using var client = new SmtpClient();
        await client.ConnectAsync(_options.Host, _options.Port, SecureSocketOptions.StartTls, cancellationToken);
        await client.AuthenticateAsync(_options.Address, _options.AppPassword, cancellationToken);

        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(_options.FromName, _options.Address));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;

        var body = new BodyBuilder
        {
            HtmlBody = message.HtmlBody,
            TextBody = message.TextBody
        };
        mime.Body = body.ToMessageBody();

        await client.SendAsync(new SendRequest(mime), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);

        _logger.LogInformation("Email '{Subject}' sent to {To}", message.Subject, message.To);
    }
}