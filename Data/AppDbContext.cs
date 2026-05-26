using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using time_banking.Models;
using time_banking.Models.Enums;

namespace time_banking.Data;

public class AppDbContext : IdentityDbContext<AppUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<TransactionHistory> TransactionHistories => Set<TransactionHistory>();
    public DbSet<Rating> Ratings => Set<Rating>();

    public override int SaveChanges()
    {
        ApplyInitialBonusForNewUsers();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyInitialBonusForNewUsers();
        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ServiceRequest>(entity =>
        {
            entity.Property(x => x.RowVersion).IsRowVersion();
            entity.HasIndex(x => x.Status);

            entity.HasOne(x => x.Creator)
                .WithMany(x => x.CreatedRequests)
                .HasForeignKey(x => x.CreatorId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Helper)
                .WithMany(x => x.AcceptedRequests)
                .HasForeignKey(x => x.HelperId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasOne(x => x.Category)
                .WithMany(x => x.ServiceRequests)
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TransactionHistory>(entity =>
        {
            entity.HasIndex(x => new { x.UserId, x.CreatedAt });

            entity.HasOne(x => x.User)
                .WithMany(x => x.Transactions)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Request)
                .WithMany(x => x.Transactions)
                .HasForeignKey(x => x.RequestId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Rating>(entity =>
        {
            entity.HasIndex(x => new { x.RequestId, x.ReviewerId }).IsUnique();

            entity.HasOne(x => x.Request)
                .WithMany(x => x.Ratings)
                .HasForeignKey(x => x.RequestId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Reviewer)
                .WithMany(x => x.GivenRatings)
                .HasForeignKey(x => x.ReviewerId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Reviewee)
                .WithMany(x => x.ReceivedRatings)
                .HasForeignKey(x => x.RevieweeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Tutoring", Description = "Academic support and mentoring.", IconName = "graduation-cap", IsActive = true },
            new Category { Id = 2, Name = "Home Repair", Description = "Basic home maintenance and repair help.", IconName = "hammer", IsActive = true },
            new Category { Id = 3, Name = "Technology Help", Description = "Device, software, and online setup assistance.", IconName = "laptop", IsActive = true },
            new Category { Id = 4, Name = "Elder Support", Description = "Companionship and light support for seniors.", IconName = "heart-handshake", IsActive = true },
            new Category { Id = 5, Name = "Language Practice", Description = "Conversation and language learning exchange.", IconName = "languages", IsActive = true },
            new Category { Id = 6, Name = "Errands", Description = "Local errands and practical day-to-day help.", IconName = "shopping-bag", IsActive = true }
        );
    }

    private void ApplyInitialBonusForNewUsers()
    {
        var newUsers = ChangeTracker.Entries<AppUser>()
            .Where(x => x.State == EntityState.Added)
            .Select(x => x.Entity)
            .ToList();

        foreach (var user in newUsers)
        {
            const decimal initialBonusHours = 10m;
            var before = user.AvailableHours;
            user.AvailableHours = before + initialBonusHours;

            var hasExistingBonus = ChangeTracker.Entries<TransactionHistory>()
                .Any(x => x.Entity.UserId == user.Id && x.Entity.Type == TransactionType.InitialBonus);

            if (hasExistingBonus)
            {
                continue;
            }

            TransactionHistories.Add(new TransactionHistory
            {
                UserId = user.Id,
                RequestId = null,
                Type = TransactionType.InitialBonus,
                Hours = initialBonusHours,
                BalanceBefore = before,
                BalanceAfter = user.AvailableHours,
                Description = "Welcome bonus for new account registration.",
                CreatedAt = DateTime.UtcNow
            });
        }
    }
}
