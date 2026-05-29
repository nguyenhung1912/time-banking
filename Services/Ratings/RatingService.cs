using Microsoft.EntityFrameworkCore;
using time_banking.Data;
using time_banking.Models;
using time_banking.Models.Enums;

namespace time_banking.Services;

public class RatingService : IRatingService
{
    private readonly AppDbContext _dbContext;

    public RatingService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task SubmitRating(int requestId, string reviewerId, int score, string? comment, CancellationToken cancellationToken = default)
    {
        if (score < 1 || score > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(score), "Score must be between 1 and 5.");
        }

        if (string.IsNullOrWhiteSpace(reviewerId))
        {
            throw new ArgumentException("Reviewer id is required.", nameof(reviewerId));
        }

        var request = await _dbContext.ServiceRequests
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == requestId, cancellationToken)
            ?? throw new InvalidOperationException("Request not found.");

        if (request.Status != RequestStatus.Completed)
        {
            throw new InvalidOperationException("Ratings can only be submitted for completed requests.");
        }

        if (string.IsNullOrWhiteSpace(request.HelperId))
        {
            throw new InvalidOperationException("Cannot submit rating: request has no helper.");
        }

        var isReviewerCreator = string.Equals(request.CreatorId, reviewerId, StringComparison.Ordinal);
        var isReviewerHelper = string.Equals(request.HelperId, reviewerId, StringComparison.Ordinal);

        if (!isReviewerCreator && !isReviewerHelper)
        {
            throw new UnauthorizedAccessException("Only request participants can submit ratings.");
        }

        var revieweeId = isReviewerCreator ? request.HelperId : request.CreatorId;

        if (string.Equals(revieweeId, reviewerId, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Users cannot rate themselves.");
        }

        var alreadyRated = await _dbContext.Ratings
            .AsNoTracking()
            .AnyAsync(x => x.RequestId == requestId && x.ReviewerId == reviewerId, cancellationToken);

        if (alreadyRated)
        {
            throw new InvalidOperationException("You have already submitted a rating for this request.");
        }

        var rating = new Rating
        {
            RequestId = requestId,
            ReviewerId = reviewerId,
            RevieweeId = revieweeId,
            Score = score,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Ratings.Add(rating);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Rating>> GetUserRatings(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        return await _dbContext.Ratings
            .AsNoTracking()
            .Include(x => x.Reviewer)
            .Include(x => x.Request)
            .Where(x => x.RevieweeId == userId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<double> GetAverageRating(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("User id is required.", nameof(userId));
        }

        var average = await _dbContext.Ratings
            .AsNoTracking()
            .Where(x => x.RevieweeId == userId)
            .Select(x => (double?)x.Score)
            .AverageAsync(cancellationToken);

        return average ?? 0d;
    }
}
