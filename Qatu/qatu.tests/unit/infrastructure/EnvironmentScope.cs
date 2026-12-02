namespace qatu.tests.unit.infrastructure;

[CollectionDefinition("Environment", DisableParallelization = true)]
public class EnvironmentCollection;

/// <summary>
/// Aísla variables de entorno y directorio actual; todo se restaura al hacer Dispose.
/// </summary>
public sealed class EnvironmentScope : IDisposable
{
    public static readonly IReadOnlyDictionary<string, string> ValidValues = new Dictionary<string, string>
    {
        ["POSTGRES_HOST"] = "localhost",
        ["POSTGRES_PORT"] = "5432",
        ["POSTGRES_DB"] = "test-db",
        ["POSTGRES_USER"] = "test-user",
        ["POSTGRES_PASSWORD"] = "test-password",
        ["SMTP_HOST"] = "smtp.test",
        ["SMTP_PORT"] = "587",
        ["SMTP_USERNAME"] = "smtp-user",
        ["SMTP_PASSWORD"] = "smtp-password",
        ["SMTP_FROM_NOTIFICATION_EMAIL"] = "no-reply@test.com",
        ["SMTP_FROM_NOTIFICATION_NAME"] = "Test Sender",
        ["CLOUDINARY_CLOUD_NAME"] = "test-cloud",
        ["CLOUDINARY_API_KEY"] = "test-key",
        ["CLOUDINARY_API_SECRET"] = "test-secret",
        ["CLOUDINARY_FOLDER"] = "test-folder"
    };

    private const string ConnectionStringVariable = "ConnectionStrings__Postgres";

    private readonly Dictionary<string, string?> _original = new();
    private readonly string _originalDirectory = Directory.GetCurrentDirectory();
    private readonly List<string> _tempDirectories = new();

    public EnvironmentScope()
    {
        foreach (var name in ValidValues.Keys.Append(ConnectionStringVariable))
        {
            _original[name] = Environment.GetEnvironmentVariable(name);
            Environment.SetEnvironmentVariable(name, null);
        }
    }

    public static IEnumerable<object[]> AllNames() => ValidValues.Keys.Select(name => new object[] { name });

    public void Set(string name, string? value) => Environment.SetEnvironmentVariable(name, value);

    public void SetAllValid()
    {
        foreach (var (name, value) in ValidValues)
            Set(name, value);
    }

    /// <summary>Crea un .env temporal y apunta el directorio actual a él (o a una subcarpeta).</summary>
    public string UseEnvFile(IDictionary<string, string> values, string? subfolder = null)
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(root);
        _tempDirectories.Add(root);
        File.WriteAllLines(Path.Combine(root, ".env"), values.Select(pair => $"{pair.Key}={pair.Value}"));

        var working = subfolder is null ? root : Path.Combine(root, subfolder);
        Directory.CreateDirectory(working);
        Directory.SetCurrentDirectory(working);
        return root;
    }

    public void Dispose()
    {
        Directory.SetCurrentDirectory(_originalDirectory);
        foreach (var (name, value) in _original)
            Environment.SetEnvironmentVariable(name, value);
        foreach (var directory in _tempDirectories)
            Directory.Delete(directory, recursive: true);
    }
}