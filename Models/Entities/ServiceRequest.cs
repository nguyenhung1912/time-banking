using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using time_banking.Models.Enums;

namespace time_banking.Models;

public class ServiceRequest
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string ContactPhone { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Address { get; set; } = string.Empty;

    [Range(1, 24)]
    public decimal RequiredHours { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.Open;

    [Required]
    public string CreatorId { get; set; } = string.Empty;

    public string? HelperId { get; set; }

    public int CategoryId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? AcceptedAt { get; set; }

    public DateTime? CompletedAt { get; set; }

    public DateTime? CompletionReportedAt { get; set; }

    public bool IsRemoved { get; set; }

    public DateTime? RemovedAt { get; set; }

    [MaxLength(500)]
    public string? RemovedReason { get; set; }

    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    [ForeignKey(nameof(CreatorId))]
    public AppUser Creator { get; set; } = null!;

    [ForeignKey(nameof(HelperId))]
    public AppUser? Helper { get; set; }

    [ForeignKey(nameof(CategoryId))]
    public Category Category { get; set; } = null!;

    public ICollection<TransactionHistory> Transactions { get; set; } = new List<TransactionHistory>();

    public ICollection<Rating> Ratings { get; set; } = new List<Rating>();
}
