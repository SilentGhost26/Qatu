using Npgsql;

namespace Qatu.Infrastructure.Configuration;

/// <summary>
/// Loads shared local settings and derives the PostgreSQL connection string.
/// </summary>
public static class EnvironmentConfiguration
{
    /// <summary>
    /// Loads the nearest .env file from the working directory or application directory.
    /// </summary>
    /// <remarks>
    /// File values override process variables. When no file exists, deployment environment
    /// variables are retained. PostgreSQL settings are combined without duplicating credentials.
    /// </remarks>
    /// <exception cref="InvalidOperationException">Thrown when required PostgreSQL settings are missing.</exception>
    /// <exception cref="FormatException">Thrown when POSTGRES_PORT is not an integer.</exception>
    public static void Load()
    {
        var path = FindFile(Directory.GetCurrentDirectory()) ?? FindFile(AppContext.BaseDirectory);
        if (path is not null)
        {
            DotNetEnv.Env.Load(path);
        }

        ConfigurePostgres();
        ValidateSmtp();
        ValidateCloudinary();
    }
    
    /// <summary>
    /// Configure the postgres environment variables 
    /// </summary>
    private static void ConfigurePostgres()
    {
        var connection = new NpgsqlConnectionStringBuilder
        {
            Host = Required("POSTGRES_HOST"),
            Port = int.Parse(Required("POSTGRES_PORT")),
            Database = Required("POSTGRES_DB"),
            Username = Required("POSTGRES_USER"),
            Password = Required("POSTGRES_PASSWORD")
        };

        Environment.SetEnvironmentVariable(
            "ConnectionStrings__Postgres",
            connection.ConnectionString
        );
    }
    
    /// <summary>
    /// Configure the SMTP environment variables
    /// </summary>
    private static void ValidateSmtp()
    {
        Required("SMTP_HOST");
        int.Parse(Required("SMTP_PORT"));
        Required("SMTP_USERNAME");
        Required("SMTP_PASSWORD");
        Required("SMTP_FROM_NOTIFICATION_EMAIL");
        Required("SMTP_FROM_NOTIFICATION_NAME");
    }

    private static void ValidateCloudinary()
    {
        Required("CLOUDINARY_CLOUD_NAME");
        Required("CLOUDINARY_API_KEY");
        Required("CLOUDINARY_API_SECRET");
        Required("CLOUDINARY_FOLDER");
    }

    private static string? FindFile(string start)
    {
        for (var directory = new DirectoryInfo(start); directory is not null; directory = directory.Parent)
        {
            var path = Path.Combine(directory.FullName, ".env");
            if (File.Exists(path))
            {
                return path;
            }
        }

        return null;
    }

    private static string Required(string name)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidOperationException($"Configure {name} in .env or the deployment environment.");
    }
}
