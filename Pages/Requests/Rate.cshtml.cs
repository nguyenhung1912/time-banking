using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using time_banking.Models;
using time_banking.Models.Enums;
using time_banking.Pages.Shared;
using time_banking.Services;
using time_banking.Helpers;

namespace time_banking.Pages.Requests;

[Authorize]
public class RateModel : AuthenticatedPageModel
{
    private readonly IRequestService _requestService;
    private readonly IRatingService _ratingService;
    private readonly IValidator<InputModel> _validator;

    public RateModel(
        IRequestService requestService,
        IRatingService ratingService,
        UserManager<AppUser> userManager,
        IValidator<InputModel> validator)
        : base(userManager)
    {
        _requestService = requestService;
        _ratingService = ratingService;
        _validator = validator;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public ServiceRequest RequestItem { get; private set; } = null!;
    public string RevieweeName { get; private set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var currentUserId = await GetCurrentUserIdAsync();
        if (currentUserId is null)
        {
            return Challenge();
        }

        RequestItem = await _requestService.GetRequestDetails(id);
        if (!CanRate(RequestItem, currentUserId))
        {
            return Forbid();
        }

        RevieweeName = ResolveRevieweeName(RequestItem, currentUserId);
        Input.Score = 5;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var currentUserId = await GetCurrentUserIdAsync();
        if (currentUserId is null)
        {
            return Challenge();
        }

        RequestItem = await _requestService.GetRequestDetails(id);
        if (!CanRate(RequestItem, currentUserId))
        {
            return Forbid();
        }

        RevieweeName = ResolveRevieweeName(RequestItem, currentUserId);

        var validationResult = await _validator.ValidateAsync(Input);
        if (!validationResult.IsValid)
        {
            foreach (var error in validationResult.Errors)
            {
                ModelState.AddModelError($"Input.{error.PropertyName}", error.ErrorMessage);
            }
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            await _ratingService.SubmitRating(id, currentUserId, Input.Score, Input.Comment);
            this.Success("Gửi đánh giá thành công.");
            return RedirectToPage("/Requests/Detail", new { id });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return Page();
        }
    }

    private static bool CanRate(ServiceRequest request, string userId)
    {
        if (request.Status != RequestStatus.Completed)
        {
            return false;
        }

        return request.CreatorId == userId || request.HelperId == userId;
    }

    private static string ResolveRevieweeName(ServiceRequest request, string userId)
    {
        if (request.CreatorId == userId)
        {
            return request.Helper is null
                ? "Helper"
                : $"{request.Helper.FirstName} {request.Helper.LastName}";
        }

        return $"{request.Creator.FirstName} {request.Creator.LastName}";
    }

    public sealed class InputModel
    {
        public int Score { get; set; } = 5;
        public string? Comment { get; set; }
    }
}
