using Qatu.Domain.Entities;

namespace qatu.domain.model;

public sealed record ProductSearchResult(
    IReadOnlyList<Product> Items,
    int TotalCount,
    int Page,
    int PageSize);