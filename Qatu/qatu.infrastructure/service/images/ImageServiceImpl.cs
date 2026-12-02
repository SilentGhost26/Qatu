using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.service;

namespace qatu.infrastructure.service.images;

public sealed class ImageServiceImpl(
    Cloudinary cloudinary,
    CloudinaryOptions options) : IImageService
{
    public async Task<UploadedImageDto> SaveImageAsync(
        ImageDto image,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (string.IsNullOrWhiteSpace(image.FileName))
            throw new InvalidStructureException("Image file name is mandatory");
        if (image.Content is null || !image.Content.CanRead || image.Length <= 0)
            throw new InvalidStructureException("Image content is mandatory");
        if (string.IsNullOrWhiteSpace(image.ContentType) ||
            !image.ContentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase))
            throw new InvalidStructureException("The uploaded file must be an image");

        if (image.Content.CanSeek)
            image.Content.Position = 0;

        var uploadParameters = new ImageUploadParams
        {
            File = new FileDescription(image.FileName, image.Content),
            Folder = options.Folder,
            UseFilename = true,
            UniqueFilename = true,
            Overwrite = false
        };

        var result = await cloudinary.UploadAsync(uploadParameters, cancellationToken);

        if (result.Error is not null)
            throw new InvalidOperationException($"Cloudinary image upload failed: {result.Error.Message}");
        if (result.SecureUrl is null || string.IsNullOrWhiteSpace(result.PublicId))
            throw new InvalidOperationException("Cloudinary returned an incomplete image upload result.");

        return new UploadedImageDto
        {
            ImageUrl = result.SecureUrl.ToString(),
            PublicId = result.PublicId
        };
    }

    public async Task RemoveImageAsync(string publicId, CancellationToken cancellationToken = default)
    {
        var deletionParam = new DeletionParams(publicId)
        {
            ResourceType = ResourceType.Image
        };

        await cloudinary.DestroyAsync(deletionParam);
    }
}
