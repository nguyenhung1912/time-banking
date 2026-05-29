using Microsoft.AspNetCore.Http;

namespace time_banking.Services;

public interface IAvatarStorageService
{
    Task<AvatarUploadResult> UploadAvatarAsync(IFormFile file, string userId, CancellationToken cancellationToken = default);
    Task<bool> DeleteAvatarAsync(string? avatarUrl, CancellationToken cancellationToken = default);
}

public sealed class AvatarUploadResult
{
    public required string Url { get; init; }
    public required string PublicId { get; init; }
}
