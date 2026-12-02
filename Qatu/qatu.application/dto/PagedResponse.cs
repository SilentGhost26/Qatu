namespace qatu.application.dto;

/// <summary>
/// Represents one page of a larger result set.
/// </summary>
/// <typeparam name="T">Type of the items returned in the page.</typeparam>
public class PagedResponse<T>
{
    /// <summary>
    /// Items contained in the requested page.
    /// </summary>
    public required IReadOnlyCollection<T> Items { get; init; }

    /// <summary>
    /// One-based number of the current page.
    /// </summary>
    public int PageNumber { get; init; }

    /// <summary>
    /// Maximum number of items requested per page.
    /// </summary>
    public int PageSize { get; init; }

    /// <summary>
    /// Total number of items across all pages.
    /// </summary>
    public int TotalItems { get; init; }

    /// <summary>
    /// Total number of pages available for the requested page size.
    /// </summary>
    public int TotalPages { get; init; }
}
