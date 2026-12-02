namespace qatu.infrastructure.service.images;

public sealed class CloudinaryOptions
{
    public required string CloudName { get; init; }
    public required string ApiKey { get; init; }
    public required string ApiSecret { get; init; }
    public required string Folder { get; init; }
}
