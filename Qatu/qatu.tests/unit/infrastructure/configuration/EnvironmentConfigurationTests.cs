using Qatu.Infrastructure.Configuration;

namespace qatu.tests.unit.infrastructure.configuration;

[Collection("Environment")]
public class EnvironmentConfigurationTests : IDisposable
{
    private readonly EnvironmentScope _env = new();

    public void Dispose() => _env.Dispose();

    [Fact]
    public void Load_WithCompleteEnvFile_BuildsPostgresConnectionString()
    {
        _env.UseEnvFile(new Dictionary<string, string>(EnvironmentScope.ValidValues));

        EnvironmentConfiguration.Load();

        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres");
        Assert.NotNull(connection);
        Assert.Contains("Host=localhost", connection);
        Assert.Contains("Port=5432", connection);
        Assert.Contains("Database=test-db", connection);
        Assert.Contains("Username=test-user", connection);
        Assert.Contains("Password=test-password", connection);
    }

    [Fact]
    public void Load_WithEnvFileInParentDirectory_FindsIt()
    {
        _env.UseEnvFile(new Dictionary<string, string>(EnvironmentScope.ValidValues), subfolder: "nested/deeper");

        EnvironmentConfiguration.Load();

        Assert.Contains("Host=localhost", Environment.GetEnvironmentVariable("ConnectionStrings__Postgres"));
    }

    [Fact]
    public void Load_FileValuesOverrideProcessVariables()
    {
        _env.Set("POSTGRES_HOST", "from-process");
        _env.UseEnvFile(new Dictionary<string, string>(EnvironmentScope.ValidValues));

        EnvironmentConfiguration.Load();

        var connection = Environment.GetEnvironmentVariable("ConnectionStrings__Postgres");
        Assert.Contains("Host=localhost", connection);
        Assert.DoesNotContain("from-process", connection);
    }

    [Theory]
    [MemberData(nameof(EnvironmentScope.AllNames), MemberType = typeof(EnvironmentScope))]
    public void Load_WhenRequiredVariableIsMissing_ThrowsInvalidOperationExceptionNamingIt(string missing)
    {
        var values = new Dictionary<string, string>(EnvironmentScope.ValidValues);
        values.Remove(missing);
        _env.UseEnvFile(values);

        var exception = Assert.Throws<InvalidOperationException>(EnvironmentConfiguration.Load);

        Assert.Contains(missing, exception.Message);
    }

    [Theory]
    [InlineData("POSTGRES_PORT")]
    [InlineData("SMTP_PORT")]
    public void Load_WhenPortIsNotAnInteger_ThrowsFormatException(string variable)
    {
        var values = new Dictionary<string, string>(EnvironmentScope.ValidValues) { [variable] = "not-a-number" };
        _env.UseEnvFile(values);

        Assert.Throws<FormatException>(EnvironmentConfiguration.Load);
    }
}