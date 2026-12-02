using qatu.application.dto;
using Qatu.Domain.Entities;
using Qatu.Domain.Enums;

namespace qatu.application.mapper;

public class RequestMapper
{
    public RequestResponseDto ToResponseDto(QatuRequest request)
    {
        return new RequestResponseDto
        {
            Id = request.Id.ToString(),
            UserId = request.UserId.ToString(),
            SellerType = request.SellerType,
            Address = request.Address,
            CompanyName = request.CompanyName,
            BusinessField = request.BusinessField,
            Status = request.Status,
            CreatedOn = request.CreatedOn,
        };
    }

    public QatuRequest ToEntity(CreateRequestDto dto, Guid userId)
    {
        return new QatuRequest
        {
            UserId = userId,
            SellerType = (SellerType)dto.SellerType!,
            Address = dto.Address,
            CompanyName = dto.CompanyName,
            BusinessField = dto.BusinessField,
        };
    }
}