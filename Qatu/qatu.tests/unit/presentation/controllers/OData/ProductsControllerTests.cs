using Moq;
using qatu.application.dto;
using qatu.application.service;
using Qatu.Controllers.OData;

namespace qatu.tests.unit.presentation.controllers.OData;

public class ProductsControllerTests
{
    [Fact]
    public void Get_SearchingCatalog_ReturnsTheDeferredQueryWithoutExecutingIt()
    {
        var service = new Mock<IProductService>();
        var query = new Mock<IQueryable<ProductCustomerResponseDto>>(MockBehavior.Strict);
        service.Setup(value => value.QueryCatalog("green tea")).Returns(query.Object);
        var controller = new ProductsController(service.Object);

        var result = controller.Get("green tea");

        Assert.Same(query.Object, result);
        service.Verify(value => value.QueryCatalog("green tea"), Times.Once);
        query.VerifyNoOtherCalls();
    }
}
