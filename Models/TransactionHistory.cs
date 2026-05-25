using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using time_banking.Models.Enums;

namespace time_banking.Models;

public class TransactionHistory
{
    public long Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    public int? RequestId { get; set; }

    public TransactionType Type { get; set; }

    [Range(0.01, double.MaxValue)]
    public decimal Hours { get; set; }

    public decimal BalanceBefore { get; set; }

    public decimal BalanceAfter { get; set; }

    [Required]
    [MaxLength(1000)]
    public string Description { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(UserId))]
    public AppUser User { get; set; } = null!;

    [ForeignKey(nameof(RequestId))]
    public ServiceRequest? Request { get; set; }
}
