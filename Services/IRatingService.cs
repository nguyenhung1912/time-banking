using time_banking.Models;

namespace time_banking.Services;

public interface IRatingService
{
    Task SubmitRating(int requestId, string reviewerId, int score, string? comment, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Rating>> GetUserRatings(string userId, CancellationToken cancellationToken = default);
    Task<double> GetAverageRating(string userId, CancellationToken cancellationToken = default);
}
