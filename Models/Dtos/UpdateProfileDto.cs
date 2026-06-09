namespace time_banking.Models.Dtos;

public sealed class UpdateProfileDto
{
    public required string FirstName { get; init; }
    public string? LastName { get; init; }
    public string? PhoneNumber { get; init; }
    public string? Address { get; init; }
    public string? AvatarUrl { get; init; }
}
