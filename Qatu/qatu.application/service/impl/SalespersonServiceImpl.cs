using qatu.application.dto;
using qatu.application.Exceptions;
using qatu.application.mapper;
using qatu.domain.repository;

namespace qatu.application.service.impl;

public class SalespersonServiceImpl(ISalespersonRepository salespersonRepository, SalespersonMapper salespersonMapper) : ISalespersonService
{
    private const int MaxPageSize = 100;
    public async Task<SalespersonResponseDto> GetSalespersonByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var salesperson = await salespersonRepository.GetByIdAsync(id, cancellationToken);
        if (salesperson is null) throw new NotFoundException("salesperson not found");
        return salespersonMapper.ToResponseDto(salesperson);
    }

    public async Task<SalespersonResponseDto> GetSalespersonByFirebaseIdAsync(string uid, CancellationToken cancellationToken = default)
    {
        var salesperson = await salespersonRepository.GetByFirebaseIdAsync(uid, cancellationToken);
        if (salesperson is null) throw new NotFoundException("salesperson not found");
        return salespersonMapper.ToResponseDto(salesperson);
    }

    public async Task<PagedResponse<SalespersonResponseDto>> GetByPaginationAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1)
            throw new InvalidStructureException("PageNumber must be greater than or equal to 1.");

        if (pageSize is < 1 or > MaxPageSize)
            throw new InvalidStructureException($"PageSize must be between 1 and {MaxPageSize}.");

        var salespersons = await salespersonRepository.GetByPaginationAsync(pageNumber, pageSize, cancellationToken);
        var totalItems = await salespersonRepository.CountAsync(cancellationToken);

        return new PagedResponse<SalespersonResponseDto>
        {
            Items = salespersons.Select(salespersonMapper.ToResponseDto).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalItems = totalItems,
            TotalPages = (int)Math.Ceiling((double)totalItems / pageSize)
        };
    }
}