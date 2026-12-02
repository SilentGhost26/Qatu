using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Qatu.Infrastructure.Persistence;
using Qatu.Infrastructure.Configuration;

namespace Qatu.Infrastructure.Persistence.Postgres;

/// <summary>
/// Creates a PostgreSQL context for Entity Framework migration tooling without starting the API.
/// </summary>
/// <remarks>
/// Shared .env settings are loaded and the connection string is derived from POSTGRES variables.
/// </remarks>
public sealed class PostgresDesignTimeDbContextFactory : IDesignTimeDbContextFactory<QatuDbContext>
{
    /// <summary>
    /// Creates the database context used to generate or apply PostgreSQL migrations.
    /// </summary>
    /// <param name="args">Tool arguments, which are not used by this factory.</param>
    /// <returns>A context configured with the PostgreSQL provider.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when ConnectionStrings__Postgres is missing or empty.
    /// </exception>
    public QatuDbContext CreateDbContext(string[] args)
    {
        EnvironmentConfiguration.Load();
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set ConnectionStrings__Postgres before running Entity Framework migration tools.");
        }

        var options = new DbContextOptionsBuilder<QatuDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new QatuDbContext(options);
    }
}
