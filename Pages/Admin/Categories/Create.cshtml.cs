using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Data;
using time_banking.Models;
using time_banking.Helpers;

namespace time_banking.Pages.Admin.Categories;

[Authorize(Roles = "Admin")]
public class CreateModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private readonly IValidator<InputModel> _validator;

    public CreateModel(AppDbContext dbContext, IValidator<InputModel> validator)
    {
        _dbContext = dbContext;
        _validator = validator;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var validationResult = await _validator.ValidateAsync(Input, cancellationToken);
        validationResult.AddToModelState(ModelState, "Input.");

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var category = new Category
        {
            Name = Input.Name.Trim()
        };

        _dbContext.Categories.Add(category);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return RedirectToPage("/Admin/Categories/Index");
    }

    public sealed class InputModel
    {
        public string Name { get; set; } = string.Empty;
    }
}
