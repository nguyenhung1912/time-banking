using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models;
using time_banking.Models.Enums;

namespace time_banking.Pages.Admin.Disputes;

[Authorize(Roles = "Admin")]
public class IndexModel : PageModel
{
    private readonly AppDbContext _dbContext;

    public IndexModel(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public IReadOnlyList<ServiceRequest> Disputes { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        Disputes = await _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(x => x.Creator)
            .Include(x => x.Helper)
            .Include(x => x.Category)
            .Where(x => x.Status == RequestStatus.Disputed)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }
}
