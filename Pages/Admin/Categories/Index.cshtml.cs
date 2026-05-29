using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Helpers;
using time_banking.Models;

namespace time_banking.Pages.Admin.Categories;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _dbContext;

    private const int PageSize = 5;

    public IndexModel(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [BindProperty(SupportsGet = true)]
    public int CurrentPage { get; set; } = 1;

    public int TotalPages { get; private set; }
    public int TotalCount { get; private set; }

    public IReadOnlyList<Category> Categories { get; private set; } = [];

    public async Task OnGetAsync([FromQuery(Name = "page")] int page = 1, CancellationToken cancellationToken = default)
    {
        CurrentPage = page < 1 ? 1 : page;

        TotalCount = await _dbContext.Categories.CountAsync(cancellationToken);
        TotalPages = PaginationHelper.ComputeTotalPages(TotalCount, PageSize);
        CurrentPage = PaginationHelper.ClampPage(CurrentPage, TotalPages);

        Categories = await _dbContext.Categories
            .AsNoTracking()
            .Include(c => c.ServiceRequests)
            .OrderBy(x => x.Name)
            .Skip((CurrentPage - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        ViewData["BaseUrl"] = "/Admin/Categories/Index";
        ViewData["CurrentPage"] = CurrentPage;
        ViewData["TotalPages"] = TotalPages;
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id, CancellationToken cancellationToken)
    {
        var category = await _dbContext.Categories
            .Include(c => c.ServiceRequests)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (category is null)
        {
            TempData["Toast.Message"] = "Không tìm thấy danh mục.";
            TempData["Toast.Type"] = "danger";
            return RedirectToPage(new { page = CurrentPage });
        }

        if (category.ServiceRequests.Any())
        {
            TempData["Toast.Message"] = $"Không thể xóa danh mục \"{category.Name}\" vì đang có yêu cầu dịch vụ liên quan.";
            TempData["Toast.Type"] = "danger";
            return RedirectToPage(new { page = CurrentPage });
        }

        _dbContext.Categories.Remove(category);
        await _dbContext.SaveChangesAsync(cancellationToken);

        TempData["Toast.Message"] = $"Xóa danh mục \"{category.Name}\" thành công.";
        TempData["Toast.Type"] = "success";
        return RedirectToPage(new { page = CurrentPage });
    }
}
