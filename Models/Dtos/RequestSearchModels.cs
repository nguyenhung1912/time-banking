using time_banking.Models.Enums;

namespace time_banking.Models.Dtos;

public sealed class RequestSearchFilter
{
    public string? Keyword { get; init; }
    public int? CategoryId { get; init; }
    public RequestStatus? Status { get; init; }
    public string? CreatorId { get; init; }
    public string? HelperId { get; init; }
    public string? UserKeyword { get; init; }
    public DateOnly? DateFrom { get; init; }
    public DateOnly? DateTo { get; init; }
    public bool? IsRemoved { get; init; }
    public string? SortBy { get; init; } = "newest";
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed class RequestSearchResult
{
    public required IReadOnlyList<ServiceRequest> Items { get; init; }
    public required int TotalCount { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
}
