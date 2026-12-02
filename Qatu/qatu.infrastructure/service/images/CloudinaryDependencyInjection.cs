using CloudinaryDotNet;
using Microsoft.Extensions.DependencyInjection;
using qatu.application.service;

namespace qatu.infrastructure.service.images;

public static class CloudinaryDependencyInjection
{
    public static IServiceCollection AddCloudinaryImages(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new CloudinaryOptions
        {
            CloudName = Required("CLOUDINARY_CLOUD_NAME"),
            ApiKey = Required("CLOUDINARY_API_KEY"),
            ApiSecret = Required("CLOUDINARY_API_SECRET"),
            Folder = Required("CLOUDINARY_FOLDER")
        };

        var cloudinary = new Cloudinary(
            new Account(options.CloudName, options.ApiKey, options.ApiSecret));
        cloudinary.Api.Secure = true;

        services.AddSingleton(options);
        services.AddSingleton(cloudinary);
        services.AddScoped<IImageService, ImageServiceImpl>();

        return services;
    }

    private static string Required(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidOperationException(
                $"Configure {name} in .env or the deployment environment.");
    }
}
