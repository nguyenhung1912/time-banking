using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace time_banking.Models;

public class AppUser : IdentityUser
{
    [Range(0, double.MaxValue)]
    public decimal AvailableHours { get; set; }

    [Range(0, double.MaxValue)]
    public decimal FrozenHours { get; set; }

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    public DateOnly? DateOfBirth { get; set; }

    [Range(0, 120)]
    public int Age { get; set; }

    [MaxLength(2048)]
    public string? AvatarUrl { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    public bool IsBanned { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ServiceRequest> CreatedRequests { get; set; } = new List<ServiceRequest>();

    public ICollection<ServiceRequest> AcceptedRequests { get; set; } = new List<ServiceRequest>();

    public ICollection<TransactionHistory> Transactions { get; set; } = new List<TransactionHistory>();

    public ICollection<Rating> GivenRatings { get; set; } = new List<Rating>();

    public ICollection<Rating> ReceivedRatings { get; set; } = new List<Rating>();

    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
