using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using qatu.infrastructure.service.email;

namespace qatu.tests.unit.infrastructure.service;

[Collection("Environment")]
public class MailkitDependencyInjectionTests : IDisposable
{
    private readonly EnvironmentScope _env = new();
    private readonly IConfiguration _configuration = new ConfigurationBuilder().Build();

    public void Dispose() => _env.Dispose();

    [Fact]
    public void AddSmtpConfiguration_WithNullServices_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            MailkitDependencyInjection.AddSmtpConfiguration(null!, _configuration));
    }

    [Fact]
    public void AddSmtpConfiguration_WithNullConfiguration_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddSmtpConfiguration(null!));
    }

    [Fact]
    public void AddSmtpConfiguration_RegistersEmailOptionsFromEnvironmentAsSingleton()
    {
        _env.SetAllValid();
        var services = new ServiceCollection();

        var result = services.AddSmtpConfiguration(_configuration);

        Assert.Same(services, result);
        Assert.Contains(services, d => d.ServiceType == typeof(EmailOptions) && d.Lifetime == ServiceLifetime.Singleton);
        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<EmailOptions>();
        Assert.Equal("smtp.test", options.Host);
        Assert.Equal(587, options.Port);
        Assert.Equal("smtp-user", options.Username);
        Assert.Equal("smtp-password", options.Password);
        Assert.Equal("no-reply@test.com", options.FromNotificationEmail);
        Assert.Equal("Test Sender", options.FromNotificationName);
    }

    [Fact]
    public void AddSmtpConfiguration_WhenPortIsNotAnInteger_ThrowsFormatException()
    {
        _env.SetAllValid();
        _env.Set("SMTP_PORT", "not-a-number");

        Assert.Throws<FormatException>(() => new ServiceCollection().AddSmtpConfiguration(_configuration));
    }

    [Fact]
    public void AddSmtpConfiguration_WhenPortIsMissing_ThrowsArgumentNullException()
    {
        _env.SetAllValid();
        _env.Set("SMTP_PORT", null);

        Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddSmtpConfiguration(_configuration));
    }
}