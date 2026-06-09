using time_banking.Models;

namespace time_banking.Models.Dtos;

public sealed class UserProfileDto
{
    public required AppUser User { get; init; }
    public required double AverageRating { get; init; }
}
