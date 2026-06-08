using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Models;
using time_banking.Services;
using time_banking.Helpers;

namespace time_banking.Pages.Admin.Users;

[Authorize(Roles = "Admin")]
public class CreateModel : PageModel
{
    private readonly UserManager<AppUser> _userManager;
    private readonly ITransactionService _transactionService;
    private readonly IValidator<InputModel> _validator;

    public CreateModel(
        UserManager<AppUser> userManager,
        ITransactionService transactionService,
        IValidator<InputModel> validator)
    {
        _userManager = userManager;
        _transactionService = transactionService;
        _validator = validator;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var validationResult = await _validator.ValidateAsync(Input);
        validationResult.AddToModelState(ModelState, "Input.");

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = new AppUser
        {
            UserName = Input.Email,
            Email = Input.Email,
            FirstName = Input.FirstName?.Trim() ?? string.Empty,
            LastName = Input.LastName?.Trim() ?? string.Empty,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, Input.Password!);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return Page();
        }

        var roleResult = await _userManager.AddToRoleAsync(user, "Member");
        if (!roleResult.Succeeded)
        {
            await _userManager.DeleteAsync(user);
            foreach (var error in roleResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return Page();
        }

        await _transactionService.GrantInitialBonus(user.Id);

        this.Success($"Đã tạo thành công người dùng {user.Email}.");
        return RedirectToPage("/Admin/Users/Index");
    }

    public class InputModel
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? Password { get; set; }
        public string? ConfirmPassword { get; set; }
    }
}
