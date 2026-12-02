using Qatu.Domain.Entities;
using Qatu.Domain.Enums;

namespace qatu.tests.unit.domain.entities;

public class QatuRequestTests
{
    [Fact]
    public void NewSalespersonRequest_StartsPendingEvaluation()
    {
        var request = new QatuRequest { Address = "123 Main Street", SellerType = SellerType.Individual };

        Assert.Equal(RequestStatus.Pending, request.Status);
    }
}
