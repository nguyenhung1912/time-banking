using time_banking.Models;

namespace time_banking.Services;

public interface ICategoryService
{
    Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Category> CreateAsync(string name, CancellationToken cancellationToken = default);
}
