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
    public DbSet<Notification> Notifications => Set<Notification>();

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

        builder.Entity<AppUser>(entity =>
        {
            entity.Property(x => x.AvailableHours).HasPrecision(18, 2);
            entity.Property(x => x.FrozenHours).HasPrecision(18, 2);
        });

        builder.Entity<ServiceRequest>(entity =>
        {
            entity.Property(x => x.RequiredHours).HasPrecision(18, 2);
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
            entity.Property(x => x.Hours).HasPrecision(18, 2);
            entity.Property(x => x.BalanceBefore).HasPrecision(18, 2);
            entity.Property(x => x.BalanceAfter).HasPrecision(18, 2);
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

        builder.Entity<Notification>(entity =>
        {
            entity.HasIndex(x => new { x.UserId, x.CreatedAt });
            entity.HasIndex(x => new { x.UserId, x.IsRead });

            entity.HasOne(x => x.User)
                .WithMany(x => x.Notifications)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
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
                Description = "Thưởng đăng ký dành cho người dùng mới.",
                CreatedAt = DateTime.UtcNow
            });
        }
    }
}
