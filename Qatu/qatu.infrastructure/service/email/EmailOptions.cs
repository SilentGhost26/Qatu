namespace qatu.infrastructure.service.email;

public class EmailOptions
{
    public required string Host { get; init; }
    public required int Port { get; init; }
    public required string Username { get; init; }
    public required string Password { get; init; }
    public required string FromNotificationEmail { get; init; }
    public required string FromNotificationName { get; init; }
}