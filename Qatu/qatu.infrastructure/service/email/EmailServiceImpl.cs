using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using qatu.application.service;

namespace qatu.infrastructure.service.email;

public class EmailServiceImpl(EmailOptions options) : IEmailService
{
    public async Task SendNotificationEmailAsync(string targetEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        var message = new MimeMessage();
        message.From.Add(
            new MailboxAddress(
                options.FromNotificationName, 
                options.FromNotificationEmail)
            );
        
        message.To.Add(MailboxAddress.Parse(targetEmail));

        message.Subject = subject;

        message.Body = new TextPart("plain")
        {
            Text = body
        };

        using var client = new SmtpClient();

        await client.ConnectAsync(
            options.Host,
            options.Port,
            SecureSocketOptions.StartTls,
            cancellationToken
        );

        await client.AuthenticateAsync(
            options.Username,
            options.Password,
             cancellationToken
        );

        await client.SendAsync(message, cancellationToken);

        await client.DisconnectAsync(true, cancellationToken);
    }
}
