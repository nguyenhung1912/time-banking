using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace time_banking.Models;

public class Rating
{
    public int Id { get; set; }

    public int RequestId { get; set; }

    [Required]
    public string ReviewerId { get; set; } = string.Empty;

    [Required]
    public string RevieweeId { get; set; } = string.Empty;

    [Range(1, 5)]
    public int Score { get; set; }

    [MaxLength(2000)]
    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(RequestId))]
    public ServiceRequest Request { get; set; } = null!;

    [ForeignKey(nameof(ReviewerId))]
    public AppUser Reviewer { get; set; } = null!;

    [ForeignKey(nameof(RevieweeId))]
    public AppUser Reviewee { get; set; } = null!;
}
