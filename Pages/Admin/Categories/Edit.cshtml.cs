using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;

namespace time_banking.Pages.Admin.Categories;

[Authorize(Roles = "Admin")]
public class EditModel : PageModel
{
    private readonly AppDbContext _dbContext;

    public EditModel(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [BindProperty(SupportsGet = true)]
    public int Id { get; set; }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var category = await _dbContext.Categories
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == Id, cancellationToken);

        if (category is null)
        {
            return NotFound();
        }

        Input = new InputModel
        {
            Name = category.Name,
            Description = category.Description,
            IconName = category.IconName
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var category = await _dbContext.Categories
            .SingleOrDefaultAsync(x => x.Id == Id, cancellationToken);

        if (category is null)
        {
            return NotFound();
        }

        category.Name = Input.Name.Trim();
        category.Description = string.IsNullOrWhiteSpace(Input.Description) ? null : Input.Description.Trim();
        category.IconName = string.IsNullOrWhiteSpace(Input.IconName) ? null : Input.IconName.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);
        return RedirectToPage("/Admin/Categories/Index");
    }

    public sealed class InputModel
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Description { get; set; }

        [MaxLength(100)]
        public string? IconName { get; set; }
    }
}
