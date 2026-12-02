namespace qatu.application.service;

public interface IEmailService
{
    Task SendNotificationEmailAsync(string targetEmail, string subject, string body, CancellationToken cancellationToken = default);
}