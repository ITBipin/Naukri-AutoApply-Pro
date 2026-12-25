using Microsoft.EntityFrameworkCore;
using NaukriAutoApplyPro.Domain.Entities;

namespace NaukriAutoApplyPro.Data;

public class NaukriDbContext : DbContext
{
    public NaukriDbContext(DbContextOptions<NaukriDbContext> options) : base(options)
    {
    }

    public DbSet<UserPreferences> UserPreferences => Set<UserPreferences>();
    public DbSet<ResumeProfile> ResumeProfiles => Set<ResumeProfile>();
    public DbSet<ResumeSkill> ResumeSkills => Set<ResumeSkill>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<JobSkill> JobSkills => Set<JobSkill>();
    public DbSet<JobApplication> JobApplications => Set<JobApplication>();
    public DbSet<ApplicationHistory> ApplicationHistories => Set<ApplicationHistory>();
    public DbSet<AutomationSettings> AutomationSettings => Set<AutomationSettings>();
    public DbSet<AutomationRun> AutomationRuns => Set<AutomationRun>();
    public DbSet<ExecutionLog> ExecutionLogs => Set<ExecutionLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Job entity configuration
        modelBuilder.Entity<Job>(entity =>
        {
            entity.HasKey(j => j.Id);
            entity.HasIndex(j => j.ExternalJobId).IsUnique();
            entity.HasIndex(j => j.JobUrl);
            entity.HasIndex(j => j.ApplicationStatus);
            entity.HasIndex(j => j.DiscoveredDate);
            entity.Property(j => j.JobTitle).HasMaxLength(256).IsRequired();
            entity.Property(j => j.CompanyName).HasMaxLength(256).IsRequired();
        });

        // JobSkill entity configuration
        modelBuilder.Entity<JobSkill>(entity =>
        {
            entity.HasKey(js => js.Id);
            entity.HasOne(js => js.Job)
                  .WithMany(j => j.Skills)
                  .HasForeignKey(js => js.JobId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(js => new { js.JobId, js.SkillName });
        });

        // ResumeProfile & ResumeSkill
        modelBuilder.Entity<ResumeProfile>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.ProfileName).HasMaxLength(128).IsRequired();
        });

        modelBuilder.Entity<ResumeSkill>(entity =>
        {
            entity.HasKey(rs => rs.Id);
            entity.HasOne(rs => rs.ResumeProfile)
                  .WithMany(r => r.Skills)
                  .HasForeignKey(rs => rs.ResumeProfileId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // JobApplication
        modelBuilder.Entity<JobApplication>(entity =>
        {
            entity.HasKey(ja => ja.Id);
            entity.HasOne(ja => ja.Job)
                  .WithMany(j => j.Applications)
                  .HasForeignKey(ja => ja.JobId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(ja => ja.ResumeProfile)
                  .WithMany()
                  .HasForeignKey(ja => ja.ResumeProfileId)
                  .OnDelete(DeleteBehavior.SetNull);
            entity.HasIndex(ja => ja.JobId).IsUnique(); // duplicate prevention: exactly one application entity per job
            entity.HasIndex(ja => ja.Status);
            entity.HasIndex(ja => ja.AppliedAt);
        });

        // ApplicationHistory
        modelBuilder.Entity<ApplicationHistory>(entity =>
        {
            entity.HasKey(ah => ah.Id);
            entity.HasOne(ah => ah.JobApplication)
                  .WithMany(ja => ja.Histories)
                  .HasForeignKey(ah => ah.JobApplicationId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(ah => ah.ChangedAt);
        });

        // AutomationRun
        modelBuilder.Entity<AutomationRun>(entity =>
        {
            entity.HasKey(ar => ar.Id);
            entity.HasIndex(ar => ar.StartedAt);
        });

        // ExecutionLog
        modelBuilder.Entity<ExecutionLog>(entity =>
        {
            entity.HasKey(el => el.Id);
            entity.HasIndex(el => el.Timestamp);
            entity.HasIndex(el => el.Level);
        });
    }
}

