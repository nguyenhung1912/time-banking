using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models;
using time_banking.Services;

namespace time_banking.Pages.Requests;

[Authorize]
public class CreateModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private readonly IRequestService _requestService;
    private readonly UserManager<AppUser> _userManager;
    private readonly IValidator<InputModel> _validator;

    public CreateModel(
        AppDbContext dbContext,
        IRequestService requestService,
        UserManager<AppUser> userManager,
        IValidator<InputModel> validator)
    {
        _dbContext = dbContext;
        _requestService = requestService;
        _userManager = userManager;
        _validator = validator;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public List<SelectListItem> CategoryOptions { get; private set; } = [];
    public decimal AvailableHours { get; private set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        AvailableHours = user.AvailableHours;
        await LoadCategoryOptionsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        AvailableHours = user.AvailableHours;

        var validationResult = await _validator.ValidateAsync(Input);
        if (!validationResult.IsValid)
        {
            foreach (var error in validationResult.Errors)
            {
                ModelState.AddModelError($"Input.{error.PropertyName}", error.ErrorMessage);
            }
        }

        if (Input.RequiredHours > AvailableHours)
        {
            ModelState.AddModelError("Input.RequiredHours", "Insufficient available hours for this request.");
        }

        if (!ModelState.IsValid)
        {
            await LoadCategoryOptionsAsync();
            return Page();
        }

        var request = await _requestService.CreateRequest(
            user.Id,
            Input.CategoryId,
            Input.Title,
            Input.Description,
            Input.RequiredHours);

        return RedirectToPage("/Requests/Detail", new { id = request.Id });
    }

    private async Task LoadCategoryOptionsAsync()
    {
        CategoryOptions = await _dbContext.Categories
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.Name
            })
            .ToListAsync();
    }

    public sealed class InputModel
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int CategoryId { get; set; }
        public decimal RequiredHours { get; set; } = 1;
    }
}
