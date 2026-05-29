using time_banking.Models;

namespace time_banking.Models.Dtos;

public sealed class UserSearchFilter
{
    public string? Keyword { get; init; }
    public bool? IsBanned { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 20;
}

public sealed class UserSearchResult
{
    public required IReadOnlyList<AppUser> Items { get; init; }
    public required int TotalCount { get; init; }
    public required int Page { get; init; }
    public required int PageSize { get; init; }
}
