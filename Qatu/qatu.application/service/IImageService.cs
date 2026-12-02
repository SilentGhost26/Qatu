using qatu.application.dto;

namespace qatu.application.service;

public interface IImageService
{
    Task<UploadedImageDto> SaveImageAsync(ImageDto image, CancellationToken cancellationToken = default);
    Task RemoveImageAsync(string publicId, CancellationToken cancellationToken = default);
}