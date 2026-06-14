using System.Security.Claims;
using FluentValidation;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Models;
using time_banking.Helpers;
using time_banking.Services;

namespace time_banking.Pages.Account;

public class LoginModel : PageModel
{
    private readonly SignInManager<AppUser> _signInManager;
    private readonly IValidator<InputModel> _validator;
    private readonly ITransactionService _transactionService;

    public LoginModel(
        SignInManager<AppUser> signInManager,
        IValidator<InputModel> validator,
        ITransactionService transactionService)
    {
        _signInManager = signInManager;
        _validator = validator;
        _transactionService = transactionService;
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

    public IActionResult OnPostExternalLogin(string provider, string? returnUrl)
    {
        var redirectUrl = Url.Page("./Login", pageHandler: "Callback", values: new { returnUrl });
        var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
        return new ChallengeResult(provider, properties);
    }

    public async Task<IActionResult> OnGetCallbackAsync(string? returnUrl, string? remoteError, CancellationToken cancellationToken)
    {
        returnUrl ??= Url.Content("~/");
        if (remoteError != null)
        {
            ModelState.AddModelError(string.Empty, $"Lỗi từ dịch vụ liên kết: {remoteError}");
            return Page();
        }

        var info = await _signInManager.GetExternalLoginInfoAsync();
        if (info == null)
        {
            ModelState.AddModelError(string.Empty, "Không lấy được thông tin đăng nhập Google.");
            return Page();
        }
        // user has logged in
        var signInResult = await _signInManager.ExternalLoginSignInAsync(info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);
        if (signInResult.Succeeded)
        {
            var user = await _signInManager.UserManager.FindByLoginAsync(info.LoginProvider, info.ProviderKey);
            if (user != null && user.IsBanned)
            {
                await _signInManager.SignOutAsync();
                return RedirectToPage("/Account/Login", new { banned = true });
            }

            if (user != null && await _signInManager.UserManager.IsInRoleAsync(user, "Admin"))
            {
                return RedirectToPage("/Admin/Index");
            }
            return LocalRedirect(returnUrl);
        }

        if (signInResult.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "Tài khoản của bạn đã bị khóa tạm thời.");
            return Page();
        }

        var email = info.Principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
        {
            ModelState.AddModelError(string.Empty, "Không lấy được Email từ tài khoản Google của bạn.");
            return Page();
        }
        // user already has an acc
        var userByEmail = await _signInManager.UserManager.FindByEmailAsync(email);
        if (userByEmail != null)
        {
            if (userByEmail.IsBanned)
            {
                ModelState.AddModelError(string.Empty, "Tài khoản đã bị khóa.");
                return Page();
            }

            var addLoginResult = await _signInManager.UserManager.AddLoginAsync(userByEmail, info);
            if (addLoginResult.Succeeded)
            {
                await _signInManager.SignInAsync(userByEmail, isPersistent: false, info.LoginProvider);
                if (await _signInManager.UserManager.IsInRoleAsync(userByEmail, "Admin"))
                {
                    return RedirectToPage("/Admin/Index");
                }
                return LocalRedirect(returnUrl);
            }

            foreach (var error in addLoginResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
            return Page();
        }

        var firstName = info.Principal.FindFirstValue(ClaimTypes.GivenName) ?? "";
        var lastName = info.Principal.FindFirstValue(ClaimTypes.Surname) ?? "";
        if (string.IsNullOrWhiteSpace(firstName))
        {
            firstName = info.Principal.FindFirstValue(ClaimTypes.Name) ?? "GoogleUser";
        }

        var newUser = new AppUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await _signInManager.UserManager.CreateAsync(newUser);
        if (createResult.Succeeded)
        {
            var roleResult = await _signInManager.UserManager.AddToRoleAsync(newUser, "Member");
            if (roleResult.Succeeded)
            {
                // lien ket tk gg voi tk moi tao
                var addLoginResult = await _signInManager.UserManager.AddLoginAsync(newUser, info);
                if (addLoginResult.Succeeded)
                {
                    await _transactionService.GrantInitialBonus(newUser.Id, cancellationToken);

                    await _signInManager.SignInAsync(newUser, isPersistent: false, info.LoginProvider);
                    return LocalRedirect(returnUrl);
                }
            }

            await _signInManager.UserManager.DeleteAsync(newUser);
        }

        foreach (var error in createResult.Errors)
        {
            ModelState.AddModelError(string.Empty, error.Description);
        }

        return Page();
    }

    public class InputModel
    {
        public string? Email { get; set; }
        public string? Password { get; set; }
        public bool RememberMe { get; set; }
    }
}
