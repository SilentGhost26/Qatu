using MimeKit;
using qatu.infrastructure.service.email;

namespace qatu.tests.unit.infrastructure.service;

public class EmailServiceImplTests
{
    [Theory]
    [InlineData("not-an-email")]
    [InlineData("")]
    public async Task SendNotificationEmailAsync_WithInvalidTargetEmail_ThrowsBeforeConnecting(string targetEmail)
    {
        var service = new EmailServiceImpl(new EmailOptions
        {
            Host = "invalid.host.test",
            Port = 587,
            Username = "user",
            Password = "password",
            FromNotificationName = "Qatu",
            FromNotificationEmail = "no-reply@qatu.test"
        });

        await Assert.ThrowsAnyAsync<Exception>(() =>
            service.SendNotificationEmailAsync(targetEmail, "subject", "body"));
    }
}