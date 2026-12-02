using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qatu.Infrastructure.Persistence.Postgres;
using qatu.application.service;
using qatu.application.mapper;
using qatu.domain.repository;
using qatu.infrastructure.persistence.postgres.impl;
using qatu.infrastructure.service;
using qatu.infrastructure.service.email;
using qatu.infrastructure.service.images;

namespace qatu.infrastructure;

/// <summary>
/// Registers infrastructure services required by the application.
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Registers the selected persistence module and Firebase identity services.
    /// </summary>
    /// <param name="services">The collection to which infrastructure services are added.</param>
    /// <param name="configuration">The PostgreSQL and Firebase configuration.</param>
    /// <returns>The service collection for further registrations.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when services or configuration is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the PostgreSQL connection string is missing or empty.
    /// </exception>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPostgresPersistence(configuration);
        services.AddSmtpConfiguration(configuration);
        services.AddCloudinaryImages();

        FirebaseApp.Create(new AppOptions
        {
            Credential = GoogleCredential.GetApplicationDefault(),
            ProjectId = configuration["Firebase:ProjectId"]
        });
        services.AddSingleton<IRoleService, RoleServiceImpl>();
        services.AddScoped<IEmailService, EmailServiceImpl>();
        services.AddScoped<IUserRepository, UserRepositoryImpl>();
        services.AddScoped<IRequestRepository, RequestRepositoryImpl>();
        services.AddScoped<ICartRepository, CartRepositoryImpl>();
        services.AddScoped<IOrderRepository, OrderRepositoryImpl>();
        services.AddScoped<ISalespersonRepository, SalespersonRepositoryImpl>();
        services.AddScoped<IProductRepository, ProductRepositoryImpl>();
        return services;
    }
}
