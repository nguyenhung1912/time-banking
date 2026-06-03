using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Models;
using time_banking.Helpers;

namespace time_banking.Pages.Account;

public class LoginModel : PageModel
{
    private readonly SignInManager<AppUser> _signInManager;
    private readonly IValidator<InputModel> _validator;

    public LoginModel(SignInManager<AppUser> signInManager, IValidator<InputModel> validator)
    {
        _signInManager = signInManager;
        _validator = validator;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public void OnGet(bool banned = false)
    {
        if (banned)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản của bạn đã bị khóa.");
        }
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var validationResult = await _validator.ValidateAsync(Input);
        validationResult.AddToModelState(ModelState, "Input.");

        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await _signInManager.UserManager.FindByEmailAsync(Input.Email!);
        if (user?.IsBanned == true)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản đã bị khóa.");
            return Page();
        }

        var signInResult = await _signInManager.PasswordSignInAsync(
            Input.Email!,
            Input.Password!,
            Input.RememberMe,
            lockoutOnFailure: true);

        if (signInResult.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(ReturnUrl) && Url.IsLocalUrl(ReturnUrl))
            {
                return LocalRedirect(ReturnUrl);
            }
            if (user != null && await _signInManager.UserManager.IsInRoleAsync(user, "Admin"))
            {
                return RedirectToPage("/Admin/Index");
            }

            return RedirectToPage("/Index");
        }

        if (signInResult.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản của bạn đã bị khóa tạm thời. Thử lại sau nhé!");
            return Page();
        }

        ModelState.AddModelError(string.Empty, "Sai thông tin đăng nhập.");
        return Page();
    }

    public class InputModel
    {
        public string? Email { get; set; }
        public string? Password { get; set; }
        public bool RememberMe { get; set; }
    }
}
