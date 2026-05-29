using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using time_banking.Options;

namespace time_banking.Services;

public sealed class CloudinaryAvatarStorageService : IAvatarStorageService
{
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg",
        "image/png",
        "image/webp"
    };

    private const long MaxFileSizeBytes = 5 * 1024 * 1024;
    private readonly Cloudinary? _cloudinary;
    private readonly CloudinaryOptions _options;
    private readonly bool _isConfigured;

    public CloudinaryAvatarStorageService(IOptions<CloudinaryOptions> options)
    {
        _options = options.Value;
        _isConfigured = !string.IsNullOrWhiteSpace(_options.CloudName)
            && !string.IsNullOrWhiteSpace(_options.ApiKey)
            && !string.IsNullOrWhiteSpace(_options.ApiSecret);

        if (_isConfigured)
        {
            var account = new Account(_options.CloudName, _options.ApiKey, _options.ApiSecret);
            _cloudinary = new Cloudinary(account);
        }
    }

    public async Task<AvatarUploadResult> UploadAvatarAsync(IFormFile file, string userId, CancellationToken cancellationToken = default)
    {
        EnsureConfigured();

        if (file.Length <= 0 || file.Length > MaxFileSizeBytes)
        {
            throw new InvalidOperationException("Avatar file size must be between 1 byte and 5MB.");
        }

        if (!AllowedContentTypes.Contains(file.ContentType))
        {
            throw new InvalidOperationException("Only JPG, PNG, or WEBP images are allowed.");
        }

        await using var stream = file.OpenReadStream();

        var request = new ImageUploadParams
        {
            File = new FileDescription(file.FileName, stream),
            Folder = _options.AvatarFolder,
            PublicId = Sanitize(userId),
            Overwrite = true
        };

        var response = await _cloudinary!.UploadAsync(request, cancellationToken);
        if (response.Error is not null || string.IsNullOrWhiteSpace(response.SecureUrl?.ToString()) || string.IsNullOrWhiteSpace(response.PublicId))
        {
            throw new InvalidOperationException(response.Error?.Message ?? "Avatar upload failed.");
        }

        return new AvatarUploadResult
        {
            Url = response.SecureUrl.ToString(),
            PublicId = response.PublicId
        };
    }

    public async Task<bool> DeleteAvatarAsync(string? avatarUrl, CancellationToken cancellationToken = default)
    {
        EnsureConfigured();

        var publicId = TryExtractPublicId(avatarUrl);
        if (string.IsNullOrWhiteSpace(publicId))
        {
            return false;
        }

        var request = new DeletionParams(publicId)
        {
            ResourceType = ResourceType.Image,
            Invalidate = true
        };

        var result = await _cloudinary!.DestroyAsync(request);
        return string.Equals(result.Result, "ok", StringComparison.OrdinalIgnoreCase)
            || string.Equals(result.Result, "not found", StringComparison.OrdinalIgnoreCase);
    }

    private void EnsureConfigured()
    {
        if (_isConfigured)
        {
            return;
        }

        var debugInfo = $"CloudName: '{_options.CloudName}', ApiKey: '{_options.ApiKey}'";
        throw new InvalidOperationException(
            $"Cloudinary is not configured ({debugInfo}). Please set Cloudinary:CloudName, Cloudinary:ApiKey, and Cloudinary:ApiSecret in appsettings.");
    }

    private static string Sanitize(string input)
    {
        return new string(input.Where(ch => char.IsLetterOrDigit(ch) || ch is '-' or '_').ToArray());
    }

    private static string? TryExtractPublicId(string? avatarUrl)
    {
        if (string.IsNullOrWhiteSpace(avatarUrl))
        {
            return null;
        }

        if (!Uri.TryCreate(avatarUrl, UriKind.Absolute, out var uri))
        {
            return null;
        }

        var path = uri.AbsolutePath;
        var marker = "/upload/";
        var idx = path.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (idx < 0)
        {
            return null;
        }

        var afterUpload = path[(idx + marker.Length)..];
        var segments = afterUpload.Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();
        if (segments.Count == 0)
        {
            return null;
        }

        if (segments[0].StartsWith("v", StringComparison.OrdinalIgnoreCase)
            && segments[0].Length > 1
            && segments[0][1..].All(char.IsDigit))
        {
            segments.RemoveAt(0);
        }

        if (segments.Count == 0)
        {
            return null;
        }

        var last = segments[^1];
        var extIndex = last.LastIndexOf('.');
        if (extIndex > 0)
        {
            segments[^1] = last[..extIndex];
        }

        return string.Join("/", segments);
    }
}
