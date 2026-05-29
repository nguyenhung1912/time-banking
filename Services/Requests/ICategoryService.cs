using Microsoft.AspNetCore.Mvc.Rendering;
using time_banking.Models;

namespace time_banking.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SelectListItem>> GetSelectListAsync(CancellationToken cancellationToken = default);
}
