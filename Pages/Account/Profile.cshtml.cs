using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using time_banking.Helpers;
using time_banking.Models;
using time_banking.Models.Dtos;
using time_banking.Pages.Shared;
using time_banking.Services;

namespace time_banking.Pages.Account;

[Authorize]
public class ProfileModel : AuthenticatedPageModel
{
    private readonly IUserService _userService;
    private readonly IRatingService _ratingService;
    private readonly IAvatarStorageService _avatarStorageService;
    private readonly IValidator<EditProfileInput> _validator;

    public ProfileModel(
        UserManager<AppUser> userManager,
        IUserService userService,
        IRatingService ratingService,
        IAvatarStorageService avatarStorageService,
        IValidator<EditProfileInput> validator)
        : base(userManager)
    {
        _userService = userService;
        _ratingService = ratingService;
        _avatarStorageService = avatarStorageService;
        _validator = validator;
    }

    public UserProfileDto? Profile { get; private set; }
    public IReadOnlyList<Models.Rating> RecentRatings { get; private set; } = [];
    public int TasksCompleted { get; private set; }
    public int TasksHelped { get; private set; }
    public bool IsSelfProfile { get; private set; }

    [BindProperty]
    public EditProfileInput Input { get; set; } = new();

    [BindProperty]
    public IFormFile? AvatarFile { get; set; }

    public async Task<IActionResult> OnGetAsync(string? userId, CancellationToken cancellationToken)
    {
        var profileUserId = ResolveProfileUserId(userId);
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

        var validationResult = await _validator.ValidateAsync(Input, cancellationToken);
        validationResult.AddToModelState(ModelState, "Input.");

        if (!ModelState.IsValid)
        {
            await LoadProfileAsync(profileUserId, cancellationToken);
            return Page();
        }

        string? newAvatarUrl = null;
        if (AvatarFile is not null)
        {
            try
            {
                var uploaded = await _avatarStorageService.UploadAvatarAsync(AvatarFile, currentUser.Id, cancellationToken);
                newAvatarUrl = uploaded.Url;
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, $"Không thể tải ảnh lên Cloudinary: {ex.Message}");
                await LoadProfileAsync(profileUserId, cancellationToken);
                return Page();
            }
        }

        await _userService.UpdateProfile(currentUser.Id, new UpdateProfileDto
        {
            FirstName = Input.FirstName,
            LastName = Input.LastName,
            PhoneNumber = Input.PhoneNumber,
            Address = Input.Address,
            AvatarUrl = newAvatarUrl
        }, cancellationToken);

        this.Success("Cập nhật hồ sơ thành công.");

        return RedirectToPage("/Account/Profile", new { userId = currentUser.Id });
    }

    private async Task LoadProfileAsync(string profileUserId, CancellationToken cancellationToken)
    {
        Profile = await _userService.GetUserProfile(profileUserId, cancellationToken);
        RecentRatings = (await _ratingService.GetUserRatings(profileUserId, cancellationToken)).Take(8).ToList();

        // Dùng GetUserDashboardStats thay vì query DbContext trực tiếp
        var stats = await _userService.GetUserDashboardStats(profileUserId, cancellationToken);
        TasksCompleted = stats.CompletedRequestsCreated;
        TasksHelped = stats.TasksHelpedTotal;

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

    private string? ResolveProfileUserId(string? userId)
    {
        if (!string.IsNullOrWhiteSpace(userId))
        {
            return userId;
        }

        return GetCurrentUserId();
    }

    public sealed class EditProfileInput
    {
        public string FirstName { get; set; } = string.Empty;
        public string? LastName { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }
    }
}
