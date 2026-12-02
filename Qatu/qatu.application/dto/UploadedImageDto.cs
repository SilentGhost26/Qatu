namespace qatu.application.dto;

public class UploadedImageDto
{
    public required string ImageUrl { get; set; }
    public required string PublicId { get; set; }
    public int Position { get; set; }
}