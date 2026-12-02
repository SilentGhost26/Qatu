namespace qatu.application.dto;

public record ImageDto
{
    public required Stream Content { get; set; }
    public required string FileName { get; set; }
    public required string ContentType { get; set; }
    public required long Length { get; set; }
}