using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qatu.Infrastructure.Persistence;

namespace Qatu.Infrastructure.Persistence.Postgres;

/// <summary>
/// Provides registration of the PostgreSQL persistence module.
/// </summary>
public static class PostgresDependencyInjection
{
    /// <summary>
    /// Registers the shared database context using the PostgreSQL provider.
    /// </summary>
    /// <param name="services">The collection receiving persistence services.</param>
    /// <param name="configuration">The configuration containing ConnectionStrings:Postgres.</param>
    /// <returns>The service collection for further registrations.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when services or configuration is null.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the PostgreSQL connection string is missing or empty.
    /// </exception>
    public static IServiceCollection AddPostgresPersistence(
        this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("Postgres");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Configure ConnectionStrings:Postgres before starting the application.");
        }

        services.AddDbContext<QatuDbContext>(options => options.UseNpgsql(connectionString));

        return services;
    }
}
