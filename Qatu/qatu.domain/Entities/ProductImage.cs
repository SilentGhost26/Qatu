namespace Qatu.Domain.Entities;

public class ProductImage
{
    public int Id { get; set; }
    public Guid ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public required string ImageUrl { get; set; }
    public required string PublicId { get; set; }
    public int Position { get; set; }
}