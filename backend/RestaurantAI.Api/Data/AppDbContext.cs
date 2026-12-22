using Microsoft.EntityFrameworkCore;
using RestaurantAI.Api.Models;

namespace RestaurantAI.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Restaurant> Restaurants => Set<Restaurant>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<DiningTable> DiningTables => Set<DiningTable>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<AspectCategory> AspectCategories => Set<AspectCategory>();
    public DbSet<SystemSetting> SystemSettings => Set<SystemSetting>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ReviewReply> ReviewReplies => Set<ReviewReply>();
    public DbSet<AIAnalysis> AIAnalyses => Set<AIAnalysis>();
    public DbSet<AIAnalysisItem> AIAnalysisItems => Set<AIAnalysisItem>();
    public DbSet<EffectiveAnalysisLabel> EffectiveAnalysisLabels => Set<EffectiveAnalysisLabel>();
    public DbSet<ReviewCorrection> ReviewCorrections => Set<ReviewCorrection>();
    public DbSet<ModelExperiment> ModelExperiments => Set<ModelExperiment>();
    public DbSet<ExperimentPrediction> ExperimentPredictions => Set<ExperimentPrediction>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<Employee> Employees => Set<Employee>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<RolePermission>()
            .HasKey(rp => new { rp.RoleID, rp.PermissionID });

        modelBuilder.Entity<Review>()
            .HasOne(r => r.OfficialAnalysis)
            .WithMany()
            .HasForeignKey(r => r.OfficialAnalysisID)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<AIAnalysis>()
            .HasOne(a => a.Review)
            .WithMany(r => r.Analyses)
            .HasForeignKey(a => a.ReviewID)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<AIAnalysisItem>()
            .HasOne(i => i.Analysis)
            .WithMany(a => a.Items)
            .HasForeignKey(i => i.AnalysisID)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<EffectiveAnalysisLabel>()
            .HasOne(e => e.Analysis)
            .WithMany(a => a.EffectiveLabels)
            .HasForeignKey(e => e.AnalysisID)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ReviewCorrection>()
            .HasOne(c => c.Analysis)
            .WithMany(a => a.Corrections)
            .HasForeignKey(c => c.AnalysisID)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ReviewCorrection>()
            .HasOne(c => c.CorrectedByUser)
            .WithMany()
            .HasForeignKey(c => c.CorrectedBy)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<ActivityLog>()
            .HasOne(l => l.User)
            .WithMany()
            .HasForeignKey(l => l.UserID)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<ReviewReply>()
            .HasOne(rp => rp.Review)
            .WithMany(r => r.Replies)
            .HasForeignKey(rp => rp.ReviewID)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<ReviewReply>()
            .HasOne(rp => rp.RepliedByUser)
            .WithMany()
            .HasForeignKey(rp => rp.RepliedBy)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<Order>()
            .HasOne(o => o.Customer)
            .WithMany()
            .HasForeignKey(o => o.CustomerID)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<Order>()
            .HasOne(o => o.CreatedByUser)
            .WithMany()
            .HasForeignKey(o => o.CreatedBy)
            .OnDelete(DeleteBehavior.NoAction);

        modelBuilder.Entity<Order>()
            .HasOne(o => o.Table)
            .WithMany()
            .HasForeignKey(o => o.TableID)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
