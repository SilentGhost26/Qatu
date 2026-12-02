using CloudinaryDotNet;
using Microsoft.Extensions.DependencyInjection;
using qatu.application.service;
using qatu.infrastructure.service.images;

namespace qatu.tests.unit.infrastructure.service;

[Collection("Environment")]
public class CloudinaryDependencyInjectionTests : IDisposable
{
    private readonly EnvironmentScope _env = new();

    public void Dispose() => _env.Dispose();

    [Fact]
    public void AddCloudinaryImages_WithNullServices_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => CloudinaryDependencyInjection.AddCloudinaryImages(null!));
    }

    [Theory]
    [InlineData("CLOUDINARY_CLOUD_NAME")]
    [InlineData("CLOUDINARY_API_KEY")]
    [InlineData("CLOUDINARY_API_SECRET")]
    [InlineData("CLOUDINARY_FOLDER")]
    public void AddCloudinaryImages_WhenVariableIsMissing_ThrowsInvalidOperationExceptionNamingIt(string name)
    {
        _env.SetAllValid();
        _env.Set(name, null);

        var exception = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddCloudinaryImages());

        Assert.Contains(name, exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AddCloudinaryImages_WhenVariableIsBlank_ThrowsInvalidOperationException(string value)
    {
        _env.SetAllValid();
        _env.Set("CLOUDINARY_FOLDER", value);

        Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddCloudinaryImages());
    }

    [Fact]
    public void AddCloudinaryImages_RegistersOptionsClientAndImageService()
    {
        _env.SetAllValid();
        var services = new ServiceCollection();

        var result = services.AddCloudinaryImages();

        Assert.Same(services, result);
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<CloudinaryOptions>();
        Assert.Equal("test-cloud", options.CloudName);
        Assert.Equal("test-key", options.ApiKey);
        Assert.Equal("test-secret", options.ApiSecret);
        Assert.Equal("test-folder", options.Folder);

        var cloudinary = provider.GetRequiredService<Cloudinary>();
        Assert.True(cloudinary.Api.Secure);
        Assert.Same(cloudinary, provider.GetRequiredService<Cloudinary>());

        using var scope = provider.CreateScope();
        Assert.IsType<ImageServiceImpl>(scope.ServiceProvider.GetRequiredService<IImageService>());
    }

    [Fact]
    public void AddCloudinaryImages_RegistersExpectedLifetimes()
    {
        _env.SetAllValid();
        var services = new ServiceCollection();

        services.AddCloudinaryImages();

        Assert.Contains(services, d => d.ServiceType == typeof(CloudinaryOptions) && d.Lifetime == ServiceLifetime.Singleton);
        Assert.Contains(services, d => d.ServiceType == typeof(Cloudinary) && d.Lifetime == ServiceLifetime.Singleton);
        Assert.Contains(services, d => d.ServiceType == typeof(IImageService) && d.Lifetime == ServiceLifetime.Scoped);
    }
}