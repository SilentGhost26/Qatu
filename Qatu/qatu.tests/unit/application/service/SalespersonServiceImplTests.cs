using Moq;
using qatu.application.Exceptions;
using qatu.application.mapper;
using qatu.application.service.impl;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;
using qatu.domain.repository;

namespace qatu.tests.unit.application.service;

public class SalespersonServiceImplTests
{
    private readonly Mock<ISalespersonRepository> _repository = new();
    private readonly SalespersonServiceImpl _service;

    public SalespersonServiceImplTests()
    {
        _service = new SalespersonServiceImpl(_repository.Object, new SalespersonMapper());
    }

    [Fact]
    public async Task GetSalespersonByIdAsync_WhenSalespersonExists_ReturnsMappedDto()
    {
        var salesperson = CreateSalesperson();
        salesperson.User = new QatuUser
        {
            FirebaseUid = "seller-uid",
            Username = "seller-user",
            Name = "Seller",
            Email = "seller@test.com"
        };
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        _repository.Setup(repository => repository.GetByIdAsync(salesperson.Id, token)).ReturnsAsync(salesperson);

        var result = await _service.GetSalespersonByIdAsync(salesperson.Id, token);

        Assert.Equal(salesperson.Id.ToString(), result.Id);
        Assert.Equal(salesperson.UserId.ToString(), result.UserId);
        Assert.Equal("seller-user", result.Username);
        Assert.Equal(SellerType.Company, result.SellerType);
        Assert.Equal("Av. Test 123", result.Address);
        Assert.Equal("Acme", result.CompanyName);
        Assert.Equal("Electronics", result.BusinessField);
        _repository.Verify(repository => repository.GetByIdAsync(salesperson.Id, token), Times.Once);
    }

    [Fact]
    public async Task GetSalespersonByIdAsync_WhenSalespersonDoesNotExist_ThrowsNotFoundException()
    {
        var id = Guid.NewGuid();
        _repository.Setup(repository => repository.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((QatuSalesperson?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetSalespersonByIdAsync(id));
    }

    [Fact]
    public async Task GetSalespersonByIdAsync_WhenRepositoryFails_PropagatesFailure()
    {
        _repository.Setup(repository => repository.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Database unavailable."));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.GetSalespersonByIdAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetSalespersonByFirebaseIdAsync_WhenSalespersonExists_ReturnsMappedDto()
    {
        var salesperson = CreateSalesperson();
        _repository.Setup(repository => repository.GetByFirebaseIdAsync("firebase-uid", It.IsAny<CancellationToken>()))
            .ReturnsAsync(salesperson);

        var result = await _service.GetSalespersonByFirebaseIdAsync("firebase-uid");

        Assert.Equal(salesperson.Id.ToString(), result.Id);
        Assert.Null(result.Username);
    }

    [Theory]
    [InlineData("unknown-uid")]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetSalespersonByFirebaseIdAsync_WhenSalespersonDoesNotExist_ThrowsNotFoundException(string uid)
    {
        _repository.Setup(repository => repository.GetByFirebaseIdAsync(uid, It.IsAny<CancellationToken>()))
            .ReturnsAsync((QatuSalesperson?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetSalespersonByFirebaseIdAsync(uid));
    }

    [Fact]
    public async Task GetByPaginationAsync_WithValidArguments_ReturnsPageWithMetadata()
    {
        var salespersons = new List<QatuSalesperson> { CreateSalesperson(), CreateSalesperson() };
        using var cancellation = new CancellationTokenSource();
        var token = cancellation.Token;
        _repository.Setup(repository => repository.GetByPaginationAsync(2, 2, token)).ReturnsAsync(salespersons);
        _repository.Setup(repository => repository.CountAsync(token)).ReturnsAsync(5);

        var result = await _service.GetByPaginationAsync(2, 2, token);

        Assert.Equal(2, result.Items.Count());
        Assert.Equal(salespersons.Select(s => s.Id.ToString()), result.Items.Select(item => item.Id));
        Assert.Equal(2, result.PageNumber);
        Assert.Equal(2, result.PageSize);
        Assert.Equal(5, result.TotalItems);
        Assert.Equal(3, result.TotalPages);
    }

    [Theory]
    [InlineData(25, 10, 3)]
    [InlineData(20, 10, 2)]
    [InlineData(1, 100, 1)]
    [InlineData(101, 100, 2)]
    [InlineData(0, 10, 0)]
    public async Task GetByPaginationAsync_CalculatesTotalPagesRoundingUp(int totalItems, int pageSize, int expectedPages)
    {
        _repository.Setup(repository => repository.GetByPaginationAsync(1, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<QatuSalesperson>());
        _repository.Setup(repository => repository.CountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(totalItems);

        var result = await _service.GetByPaginationAsync(1, pageSize);

        Assert.Empty(result.Items);
        Assert.Equal(totalItems, result.TotalItems);
        Assert.Equal(expectedPages, result.TotalPages);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public async Task GetByPaginationAsync_WithPageSizeAtBoundaries_IsAccepted(int pageSize)
    {
        _repository.Setup(repository => repository.GetByPaginationAsync(1, pageSize, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<QatuSalesperson>());
        _repository.Setup(repository => repository.CountAsync(It.IsAny<CancellationToken>())).ReturnsAsync(0);

        var result = await _service.GetByPaginationAsync(1, pageSize);

        Assert.Equal(pageSize, result.PageSize);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public async Task GetByPaginationAsync_WithInvalidPageNumber_ThrowsAndDoesNotQueryRepository(int pageNumber)
    {
        var exception = await Assert.ThrowsAsync<InvalidStructureException>(() =>
            _service.GetByPaginationAsync(pageNumber, 10));

        Assert.Contains("PageNumber", exception.Message);
        _repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(101)]
    [InlineData(1000)]
    public async Task GetByPaginationAsync_WithInvalidPageSize_ThrowsAndDoesNotQueryRepository(int pageSize)
    {
        var exception = await Assert.ThrowsAsync<InvalidStructureException>(() =>
            _service.GetByPaginationAsync(1, pageSize));

        Assert.Contains("PageSize", exception.Message);
        _repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task GetByPaginationAsync_WhenCountFails_PropagatesFailure()
    {
        _repository.Setup(repository => repository.GetByPaginationAsync(1, 10, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<QatuSalesperson>());
        _repository.Setup(repository => repository.CountAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Count failed."));

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.GetByPaginationAsync(1, 10));
    }

    private static QatuSalesperson CreateSalesperson() => new()
    {
        Id = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        SellerType = SellerType.Company,
        Address = "Av. Test 123",
        CompanyName = "Acme",
        BusinessField = "Electronics"
    };
}