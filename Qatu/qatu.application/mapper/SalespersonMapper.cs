using qatu.application.dto;
using Qatu.Domain.Entities;

namespace qatu.application.mapper;

public class SalespersonMapper
{
    public SalespersonResponseDto ToResponseDto(QatuSalesperson salesperson)
    {
        return new SalespersonResponseDto
        {
            Id = salesperson.Id.ToString(),
            UserId = salesperson.UserId.ToString(),
            Username = salesperson.User?.Username,
            SellerType = salesperson.SellerType,
            Address = salesperson.Address,
            CompanyName = salesperson.CompanyName,
            BusinessField = salesperson.BusinessField,
        };
    }

    public QatuSalesperson FromRequestToEntity(QatuRequest request)
    {
        return new QatuSalesperson
        {
            UserId = request.UserId,
            SellerType = request.SellerType,
            Address = request.Address,
            CompanyName = request.CompanyName,
            BusinessField = request.BusinessField,
        };
    }
}