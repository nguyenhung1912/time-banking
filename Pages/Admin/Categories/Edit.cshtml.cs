using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Helpers;

namespace time_banking.Pages.Admin.Categories;

[Authorize(Roles = "Admin")]
public class EditModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private readonly IValidator<InputModel> _validator;

    public EditModel(AppDbContext dbContext, IValidator<InputModel> validator)
    {
        _dbContext = dbContext;
        _validator = validator;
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
            Name = category.Name
        };

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(Input, cancellationToken);
        validationResult.AddToModelState(ModelState, "Input.");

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

        await _dbContext.SaveChangesAsync(cancellationToken);
        return RedirectToPage("/Admin/Categories/Index");
    }

    public sealed class InputModel
    {
        public string Name { get; set; } = string.Empty;
    }
}
