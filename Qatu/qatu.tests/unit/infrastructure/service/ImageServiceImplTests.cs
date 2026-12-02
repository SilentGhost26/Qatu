using CloudinaryDotNet;
using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.infrastructure.service.images;

namespace qatu.tests.unit.infrastructure.service;

public class ImageServiceImplTests
{
    private readonly ImageServiceImpl _service = new(
        new Cloudinary(new Account("cloud", "key", "secret")),
        new CloudinaryOptions
        {
            CloudName = "cloud",
            ApiKey = "key",
            ApiSecret = "secret",
            Folder = "qatu-tests"
        });

    [Fact]
    public async Task SaveImageAsync_WithNullImage_ThrowsArgumentNullException()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => _service.SaveImageAsync(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SaveImageAsync_WithBlankFileName_ThrowsInvalidStructureException(string fileName)
    {
        var exception = await Assert.ThrowsAsync<InvalidStructureException>(() =>
            _service.SaveImageAsync(NewImage(fileName: fileName)));

        Assert.Contains("file name is mandatory", exception.Message);
    }

    [Fact]
    public async Task SaveImageAsync_WithNullContent_ThrowsInvalidStructureException()
    {
        var image = NewImage();
        image.Content = null!;

        var exception = await Assert.ThrowsAsync<InvalidStructureException>(() => _service.SaveImageAsync(image));

        Assert.Contains("content is mandatory", exception.Message);
    }

    [Fact]
    public async Task SaveImageAsync_WithUnreadableContent_ThrowsInvalidStructureException()
    {
        var content = new MemoryStream(new byte[] { 1, 2, 3 });
        content.Dispose();

        var exception = await Assert.ThrowsAsync<InvalidStructureException>(() =>
            _service.SaveImageAsync(NewImage(content: content)));

        Assert.Contains("content is mandatory", exception.Message);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task SaveImageAsync_WithNonPositiveLength_ThrowsInvalidStructureException(long length)
    {
        var exception = await Assert.ThrowsAsync<InvalidStructureException>(() =>
            _service.SaveImageAsync(NewImage(length: length)));

        Assert.Contains("content is mandatory", exception.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("text/plain")]
    [InlineData("application/pdf")]
    public async Task SaveImageAsync_WhenContentTypeIsNotAnImage_ThrowsInvalidStructureException(string contentType)
    {
        var exception = await Assert.ThrowsAsync<InvalidStructureException>(() =>
            _service.SaveImageAsync(NewImage(contentType: contentType)));

        Assert.Contains("must be an image", exception.Message);
    }

    private static ImageDto NewImage(
        string fileName = "photo.png",
        Stream? content = null,
        string contentType = "image/png",
        long length = 3) => new()
    {
        FileName = fileName,
        Content = content ?? new MemoryStream(new byte[] { 1, 2, 3 }),
        ContentType = contentType,
        Length = length
    };
}