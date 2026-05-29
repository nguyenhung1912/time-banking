using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using time_banking.Models;
using time_banking.Services;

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
        CategoryOptions = await _categoryService.GetSelectListAsync(cancellationToken);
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
            ModelState.AddModelError("Input.RequiredHours", "Số giờ yêu cầu vượt quá số giờ khả dụng.");
        }

        if (!ModelState.IsValid)
        {
            CategoryOptions = await _categoryService.GetSelectListAsync(cancellationToken);
            return Page();
        }

        var request = await _requestService.CreateRequest(
            user.Id,
            Input.CategoryId!.Value,
            Input.Title!,
            Input.Description!,
            Input.ContactPhone!,
            Input.Address!,
            Input.RequiredHours!.Value);

        return RedirectToPage("/Requests/Detail", new { id = request.Id });
    }

    public sealed class InputModel
    {
        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng nhập tiêu đề yêu cầu.")]
        public string? Title { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng nhập mô tả chi tiết công việc.")]
        public string? Description { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng nhập số điện thoại liên hệ.")]
        public string? ContactPhone { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng nhập địa chỉ cụ thể.")]
        public string? Address { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng chọn danh mục dịch vụ.")]
        public int? CategoryId { get; set; }

        [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Vui lòng nhập số giờ ngân sách.")]
        public decimal? RequiredHours { get; set; } = 1;
    }
}
