using Qatu.Domain.Entities;
using Qatu.Domain.Enums;

namespace qatu.tests.unit.domain.entities;

public class QatuUserTests
{
    [Fact]
    public void NewUser_StartsAsCustomerWithoutAdministrativePrivileges()
    {
        var user = new QatuUser { FirebaseUid = "customer-uid", Username = "customer",
            Name = "Customer", Email = "customer@example.com" };

        Assert.Equal(UserRole.Customer, user.Role);
    }
}
