using System.Linq;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Models;
using time_banking.Services;
using time_banking.Helpers;

namespace time_banking.Pages.Requests;

[Authorize]
public class CreateModel : PageModel
{
    private readonly ICategoryService _categoryService;
    private readonly IRequestService _requestService;
    private readonly UserManager<AppUser> _userManager;
    private readonly IValidator<InputModel> _validator;

    public CreateModel(
        ICategoryService categoryService,
        IRequestService requestService,
        UserManager<AppUser> userManager,
        IValidator<InputModel> validator)
    {
        _categoryService = categoryService;
        _requestService = requestService;
        _userManager = userManager;
        _validator = validator;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public IReadOnlyList<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> CategoryOptions { get; private set; } = [];
    public decimal AvailableHours { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        AvailableHours = user.AvailableHours;
        var options = (await _categoryService.GetAllAsync(cancellationToken))
            .Select(x => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.Name
            }).ToList();
        options.Add(new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
        {
            Value = "0",
            Text = "Khác"
        });
        CategoryOptions = options;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        AvailableHours = user.AvailableHours;

        var validationResult = await _validator.ValidateAsync(Input, cancellationToken);
        validationResult.AddToModelState(ModelState, "Input.");

        if (Input.RequiredHours > AvailableHours)
        {
            ModelState.AddModelError("Input.RequiredHours", "Số giờ yêu cầu vượt quá số giờ khả dụng.");
        }

        if (!ModelState.IsValid)
        {
            var options = (await _categoryService.GetAllAsync(cancellationToken))
                .Select(x => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Name
                }).ToList();
            options.Add(new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = "0",
                Text = "Khác"
            });
            CategoryOptions = options;
            return Page();
        }

        int finalCategoryId = Input.CategoryId!.Value;
        if (finalCategoryId == 0 && !string.IsNullOrWhiteSpace(Input.NewCategoryName))
        {
            var newCategory = await _categoryService.CreateAsync(Input.NewCategoryName, cancellationToken);
            finalCategoryId = newCategory.Id;
        }

        var request = await _requestService.CreateRequest(
            user.Id,
            finalCategoryId,
            Input.Title!,
            Input.Description!,
            Input.ContactPhone!,
            Input.Address!,
            Input.RequiredHours!.Value);

        return RedirectToPage("/Requests/Detail", new { id = request.Id });
    }

    public sealed class InputModel
    {
        public string? Title { get; set; }
        public string? Description { get; set; }
        public string? ContactPhone { get; set; }
        public string? Address { get; set; }
        public int? CategoryId { get; set; }
        public string? NewCategoryName { get; set; }
        public decimal? RequiredHours { get; set; } = 1;
    }
}
