using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Qatu.Infrastructure.Persistence;
using Qatu.Infrastructure.Persistence.Postgres;

namespace qatu.tests.unit.infrastructure.persistence;

public class PostgresDependencyInjectionTests
{
    private static IConfiguration NewConfiguration(string? connectionString) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Postgres"] = connectionString })
            .Build();

    [Fact]
    public void AddPostgresPersistence_WithNullServices_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() =>
            PostgresDependencyInjection.AddPostgresPersistence(null!, NewConfiguration("Host=localhost")));
    }

    [Fact]
    public void AddPostgresPersistence_WithNullConfiguration_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new ServiceCollection().AddPostgresPersistence(null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void AddPostgresPersistence_WithMissingOrBlankConnectionString_ThrowsInvalidOperationException(
        string? connectionString)
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddPostgresPersistence(NewConfiguration(connectionString)));

        Assert.Contains("ConnectionStrings:Postgres", exception.Message);
    }

    [Fact]
    public void AddPostgresPersistence_RegistersDbContextWithNpgsqlProvider()
    {
        var services = new ServiceCollection();

        var result = services.AddPostgresPersistence(
            NewConfiguration("Host=localhost;Port=5432;Database=test-db;Username=test-user;Password=test-password"));

        Assert.Same(services, result);
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<QatuDbContext>();
        Assert.Equal("Npgsql.EntityFrameworkCore.PostgreSQL", context.Database.ProviderName);
    }
}