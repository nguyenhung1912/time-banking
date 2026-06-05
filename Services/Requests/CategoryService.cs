using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models;

namespace time_banking.Services;

public sealed class CategoryService : ICategoryService
{
    private readonly AppDbContext _dbContext;

    public CategoryService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Category>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Categories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }
    public async Task<Category> CreateAsync(string name, CancellationToken cancellationToken = default)
    {
        var trimmed = name.Trim();
        var existing = await _dbContext.Categories
            .FirstOrDefaultAsync(x => x.Name.ToLower() == trimmed.ToLower(), cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var category = new Category { Name = trimmed };
        _dbContext.Categories.Add(category);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return category;
    }
}
