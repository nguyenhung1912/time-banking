using time_banking.Models;
using time_banking.Models.Enums;

namespace time_banking.Models.Dtos;

public sealed class TransactionSearchFilter
{
    public string? UserId { get; init; }
    public string? UserKeyword { get; init; }
    public TransactionType? Type { get; init; }
    public DateOnly? DateFrom { get; init; }
    public DateOnly? DateTo { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed class TransactionSearchResult
{
    public required IReadOnlyList<TransactionHistory> Items { get; init; }
    public required int TotalCount { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
}
