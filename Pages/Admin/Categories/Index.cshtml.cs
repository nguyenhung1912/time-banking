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
    public int PageNumber { get; set; } = 1;

    public int TotalPages { get; private set; }
    public int TotalCount { get; private set; }

    public IReadOnlyList<Category> Categories { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        if (PageNumber < 1)
        {
            PageNumber = 1;
        }

        TotalCount = await _dbContext.Categories.CountAsync(cancellationToken);
        TotalPages = PaginationHelper.ComputeTotalPages(TotalCount, PageSize);
        PageNumber = PaginationHelper.ClampPage(PageNumber, TotalPages);

        Categories = await _dbContext.Categories
            .AsNoTracking()
            .Include(c => c.ServiceRequests)
            .OrderBy(x => x.Name)
            .Skip((PageNumber - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);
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
            return RedirectToPage(new { PageNumber });
        }

        if (category.ServiceRequests.Any())
        {
            TempData["Toast.Message"] = $"Không thể xóa danh mục \"{category.Name}\" vì đang có yêu cầu dịch vụ liên quan.";
            TempData["Toast.Type"] = "danger";
            return RedirectToPage(new { PageNumber });
        }

        _dbContext.Categories.Remove(category);
        await _dbContext.SaveChangesAsync(cancellationToken);

        TempData["Toast.Message"] = $"Xóa danh mục \"{category.Name}\" thành công.";
        TempData["Toast.Type"] = "success";
        return RedirectToPage(new { PageNumber });
    }
}
