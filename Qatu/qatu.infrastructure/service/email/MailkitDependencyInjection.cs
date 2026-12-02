using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace qatu.infrastructure.service.email;

public static class MailkitDependencyInjection
{
    public static IServiceCollection AddSmtpConfiguration(
        this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddSingleton(new EmailOptions
        {
            Host = Environment.GetEnvironmentVariable("SMTP_HOST")!,
            Port = int.Parse(
                Environment.GetEnvironmentVariable("SMTP_PORT")!
            ),
            Username = Environment.GetEnvironmentVariable("SMTP_USERNAME")!,
            Password = Environment.GetEnvironmentVariable("SMTP_PASSWORD")!,
            FromNotificationEmail =  Environment.GetEnvironmentVariable("SMTP_FROM_NOTIFICATION_EMAIL")!,
            FromNotificationName = Environment.GetEnvironmentVariable("SMTP_FROM_NOTIFICATION_NAME")!
        });

        return services;
    }
}
