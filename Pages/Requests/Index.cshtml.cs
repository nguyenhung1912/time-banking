using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models;
using time_banking.Models.Dtos;
using time_banking.Models.Enums;
using time_banking.Services;

namespace time_banking.Pages.Requests;

public class IndexModel : PageModel
{
    private readonly IRequestService _requestService;
    private readonly ICategoryService _categoryService;
    private readonly AppDbContext _dbContext;

    public IndexModel(IRequestService requestService, ICategoryService categoryService, AppDbContext dbContext)
    {
        _requestService = requestService;
        _categoryService = categoryService;
        _dbContext = dbContext;
    }

    [BindProperty(SupportsGet = true)]
    public string? Keyword { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? CategoryId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string SortBy { get; set; } = "newest";

    [BindProperty(SupportsGet = true)]
    public int CurrentPage { get; set; } = 1;

    public IReadOnlyList<ServiceRequest> Requests { get; private set; } = [];
    public IReadOnlyList<Category> Categories { get; private set; } = [];
    public IReadOnlyDictionary<string, double> CreatorAverageRatings { get; private set; } = new Dictionary<string, double>();
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }
    public const int PageSize = 6;

    public async Task OnGetAsync([FromQuery(Name = "page")] int page = 1)
    {
        CurrentPage = page < 1 ? 1 : page;
        Categories = await _categoryService.GetAllAsync();

        var result = await _requestService.GetFilteredRequests(new RequestSearchFilter
        {
            Keyword = Keyword,
            CategoryId = CategoryId,
            SortBy = SortBy,
            Page = CurrentPage,
            PageSize = PageSize,
            Status = RequestStatus.Open
        });

        Requests = result.Items;
        TotalCount = result.TotalCount;
        TotalPages = (int)Math.Ceiling((double)TotalCount / PageSize);

        var creatorIds = Requests
            .Select(x => x.CreatorId)
            .Distinct()
            .ToList();

        if (creatorIds.Count > 0)
        {
            CreatorAverageRatings = await _dbContext.Ratings
                .AsNoTracking()
                .Where(x => creatorIds.Contains(x.RevieweeId))
                .GroupBy(x => x.RevieweeId)
                .Select(x => new
                {
                    UserId = x.Key,
                    AverageScore = x.Average(r => (double)r.Score)
                })
                .ToDictionaryAsync(x => x.UserId, x => x.AverageScore);
        }

        var query = new List<string>();
        if (!string.IsNullOrWhiteSpace(Keyword)) query.Add($"keyword={Uri.EscapeDataString(Keyword)}");
        if (CategoryId.HasValue) query.Add($"categoryId={CategoryId.Value}");
        if (!string.IsNullOrWhiteSpace(SortBy)) query.Add($"sortBy={Uri.EscapeDataString(SortBy)}");
        ViewData["BaseUrl"] = "/Requests/Index" + (query.Count > 0 ? "?" + string.Join("&", query) : "");
        ViewData["CurrentPage"] = CurrentPage;
        ViewData["TotalPages"] = TotalPages;
    }

    public string BuildPageUrl(int page)
    {
        var query = new List<string> { $"page={page}" };

        if (!string.IsNullOrWhiteSpace(Keyword))
        {
            query.Add($"keyword={Uri.EscapeDataString(Keyword)}");
        }

        if (CategoryId.HasValue)
        {
            query.Add($"categoryId={CategoryId.Value}");
        }

        if (!string.IsNullOrWhiteSpace(SortBy))
        {
            query.Add($"sortBy={Uri.EscapeDataString(SortBy)}");
        }

        return $"/Requests/Index?{string.Join("&", query)}";
    }
}
