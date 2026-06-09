namespace time_banking.Helpers;

public static class PaginationHelper
{
    public static int ComputeTotalPages(int totalCount, int pageSize)
    {
        if (pageSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), "PageSize phải lớn hơn 0.");
        }

        return Math.Max(1, (int)Math.Ceiling((double)totalCount / pageSize));
    }

    public static int ClampPage(int page, int totalPages)
        => Math.Max(1, Math.Min(page, Math.Max(1, totalPages)));
}
