using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models;
using time_banking.Models.Enums;
using time_banking.Services;

namespace time_banking.Pages.Account;

public class ProfileModel : PageModel
{
    private readonly AppDbContext _dbContext;
    private readonly UserManager<AppUser> _userManager;
    private readonly IUserService _userService;
    private readonly IRatingService _ratingService;
    private readonly IAvatarStorageService _avatarStorageService;

    public ProfileModel(
        AppDbContext dbContext,
        UserManager<AppUser> userManager,
        IUserService userService,
        IRatingService ratingService,
        IAvatarStorageService avatarStorageService)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _userService = userService;
        _ratingService = ratingService;
        _avatarStorageService = avatarStorageService;
    }

    public UserProfileDto? Profile { get; private set; }
    public IReadOnlyList<Rating> RecentRatings { get; private set; } = [];
    public int TasksCompleted { get; private set; }
    public int TasksHelped { get; private set; }
    public bool IsSelfProfile { get; private set; }

    [BindProperty]
    public EditProfileInput Input { get; set; } = new();

    [BindProperty]
    public IFormFile? AvatarFile { get; set; }

    public async Task<IActionResult> OnGetAsync(string? userId, CancellationToken cancellationToken)
    {
        var profileUserId = await ResolveProfileUserId(userId);
        if (profileUserId is null)
        {
            return Challenge();
        }

        await LoadProfileAsync(profileUserId, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? userId, CancellationToken cancellationToken)
    {
        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser is null)
        {
            return Challenge();
        }

        var profileUserId = string.IsNullOrWhiteSpace(userId) ? currentUser.Id : userId;
        if (!string.Equals(profileUserId, currentUser.Id, StringComparison.Ordinal))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            await LoadProfileAsync(profileUserId, cancellationToken);
            return Page();
        }

        var user = await _dbContext.Users.SingleOrDefaultAsync(x => x.Id == currentUser.Id, cancellationToken);
        if (user is null)
        {
            return NotFound();
        }

        user.FirstName = Input.FirstName.Trim();
        user.LastName = Input.LastName?.Trim() ?? string.Empty;
        user.PhoneNumber = string.IsNullOrWhiteSpace(Input.PhoneNumber) ? null : Input.PhoneNumber.Trim();
        user.Address = string.IsNullOrWhiteSpace(Input.Address) ? null : Input.Address.Trim();

        if (AvatarFile is not null)
        {
            try
            {
                var uploaded = await _avatarStorageService.UploadAvatarAsync(AvatarFile, user.Id, cancellationToken);
                user.AvatarUrl = uploaded.Url;
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"Không thể tải ảnh lên Cloudinary: {ex.Message}");
                await LoadProfileAsync(profileUserId, cancellationToken);
                return Page();
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        TempData["Toast.Message"] = "Cập nhật hồ sơ thành công.";
        TempData["Toast.Type"] = "success";

        return RedirectToPage(new { userId = currentUser.Id });
    }

    private async Task LoadProfileAsync(string profileUserId, CancellationToken cancellationToken)
    {
        Profile = await _userService.GetUserProfile(profileUserId, cancellationToken);
        RecentRatings = (await _ratingService.GetUserRatings(profileUserId, cancellationToken)).Take(8).ToList();

        TasksCompleted = await _dbContext.ServiceRequests.CountAsync(
            x => x.CreatorId == profileUserId && x.Status == RequestStatus.Completed,
            cancellationToken);

        TasksHelped = await _dbContext.ServiceRequests.CountAsync(
            x => x.HelperId == profileUserId && x.Status == RequestStatus.Completed,
            cancellationToken);

        var currentUser = await _userManager.GetUserAsync(User);
        IsSelfProfile = currentUser is not null && string.Equals(currentUser.Id, profileUserId, StringComparison.Ordinal);

        if (IsSelfProfile)
        {
            Input = new EditProfileInput
            {
                FirstName = Profile.User.FirstName,
                LastName = Profile.User.LastName,
                PhoneNumber = Profile.User.PhoneNumber,
                Address = Profile.User.Address
            };
        }
    }

    private async Task<string?> ResolveProfileUserId(string? userId)
    {
        if (!string.IsNullOrWhiteSpace(userId))
        {
            return userId;
        }

        var currentUser = await _userManager.GetUserAsync(User);
        return currentUser?.Id;
    }

    public sealed class EditProfileInput
    {
        [Required(ErrorMessage = "Vui lòng nhập tên của bạn.")]
        [MaxLength(100, ErrorMessage = "Tên không được vượt quá 100 ký tự.")]
        public string FirstName { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? LastName { get; set; }

        [Phone(ErrorMessage = "Số điện thoại không hợp lệ.")]
        [MaxLength(20, ErrorMessage = "Số điện thoại không được vượt quá 20 ký tự.")]
        public string? PhoneNumber { get; set; }

        [MaxLength(500, ErrorMessage = "Địa chỉ không được vượt quá 500 ký tự.")]
        public string? Address { get; set; }
    }
}
