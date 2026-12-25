using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NaukriAutoApplyPro.Domain.Entities;
using NaukriAutoApplyPro.Domain.Enums;

namespace NaukriAutoApplyPro.Data;

public interface IDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task BackupDatabaseAsync(string targetPath, CancellationToken cancellationToken = default);
}

public class DatabaseInitializer : IDatabaseInitializer
{
    private readonly NaukriDbContext _context;
    private readonly ILogger<DatabaseInitializer> _logger;

    public DatabaseInitializer(NaukriDbContext context, ILogger<DatabaseInitializer> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Initializing SQLite Database...");
        await _context.Database.EnsureCreatedAsync(cancellationToken);

        // Seed default preferences if not exist
        if (!await _context.UserPreferences.AnyAsync(cancellationToken))
        {
            var defaultPreferences = new UserPreferences
            {
                MinExperienceYears = 9.0,
                MaxExperienceYears = 10.0,
                CurrentDesignation = "Senior Full Stack Developer",
                PreferredDesignations = "Senior Full Stack Developer;Lead Full Stack Developer;Technical Lead;Senior .NET Developer;.NET Architect",
                PrimarySkills = "C#;.NET;.NET Core;ASP.NET Core;Web API",
                FrontendSkills = "Angular;React",
                CloudSkills = "Microsoft Azure",
                ArchitectureSkills = "Microservices;CQRS;Clean Architecture;Design Patterns;System Design",
                DatabaseSkills = "SQL Server;MongoDB;Redis",
                SecondarySkills = "Git;GitHub Actions;Docker;CI/CD",
                PreferredLocations = "Pune;Bangalore;Hyderabad;Remote India",
                WorkModePreference = WorkMode.Any,
                MinExpectedCtcLpa = 33.0m,
                MaxExpectedCtcLpa = 45.0m,
                EmploymentType = "Full Time, Permanent",
                NoticePeriodDays = 30,
                MaxJobPostingAgeDays = 15,
                MinMatchingPercentage = 75.0,
                WeightTechnicalSkills = 0.40,
                WeightExperience = 0.20,
                WeightDesignation = 0.15,
                WeightLocation = 0.10,
                WeightSalary = 0.10,
                WeightOtherPreferences = 0.05,
                UpdatedAt = DateTime.UtcNow
            };

            await _context.UserPreferences.AddAsync(defaultPreferences, cancellationToken);
        }

        // Seed default automation settings if not exist
        if (!await _context.AutomationSettings.AnyAsync(cancellationToken))
        {
            var defaultSettings = new AutomationSettings
            {
                Mode = ApplicationMode.SemiAutomatic,
                MaxApplicationsPerRun = 10,
                MaxApplicationsPerDay = 25,
                MinMatchingPercentage = 75.0,
                AllowedJobSources = "Naukri",
                EnableWindowsStartup = false,
                EnableDailyScheduler = true,
                ScheduledTime = new TimeSpan(10, 0, 0),
                BrowserType = "Chromium",
                RequireApprovalBeforeSubmission = true,
                LogLevel = LogLevelType.Information,
                Theme = "Dark",
                UpdatedAt = DateTime.UtcNow
            };

            await _context.AutomationSettings.AddAsync(defaultSettings, cancellationToken);
        }

        // Seed initial default resume profile matching the requested specification
        if (!await _context.ResumeProfiles.AnyAsync(cancellationToken))
        {
            var defaultProfile = new ResumeProfile
            {
                ProfileName = "Senior .NET Lead Profile",
                OriginalFileName = "Candidate_Resume.pdf",
                FilePath = "resumes/sample_resume.pdf",
                ExtractedText = "Senior Full Stack .NET Developer with 9.5 years experience in C#, .NET Core, ASP.NET Core, Angular, React, Azure, Microservices, SQL Server, MongoDB, Docker, CI/CD.",
                YearsOfExperience = 9.5,
                CurrentDesignation = "Senior Full Stack Developer",
                PreviousDesignations = "Technical Lead;Software Engineer",
                PreferredLocations = "Pune;Bangalore;Hyderabad;Remote India",
                Education = "Bachelor of Engineering in Computer Science",
                Certifications = "Microsoft Certified: Azure Developer Associate",
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var skills = new List<ResumeSkill>
            {
                new() { SkillName = "C#", Category = "Language", YearsOfExperience = 9, IsPrimary = true },
                new() { SkillName = ".NET", Category = "Framework", YearsOfExperience = 9, IsPrimary = true },
                new() { SkillName = ".NET Core", Category = "Framework", YearsOfExperience = 8, IsPrimary = true },
                new() { SkillName = "ASP.NET Core", Category = "Framework", YearsOfExperience = 8, IsPrimary = true },
                new() { SkillName = "Web API", Category = "Backend", YearsOfExperience = 8, IsPrimary = true },
                new() { SkillName = "Angular", Category = "Frontend", YearsOfExperience = 6, IsPrimary = true },
                new() { SkillName = "React", Category = "Frontend", YearsOfExperience = 4, IsPrimary = false },
                new() { SkillName = "Microsoft Azure", Category = "Cloud", YearsOfExperience = 6, IsPrimary = true },
                new() { SkillName = "Microservices", Category = "Architecture", YearsOfExperience = 6, IsPrimary = true },
                new() { SkillName = "CQRS", Category = "Architecture", YearsOfExperience = 5, IsPrimary = false },
                new() { SkillName = "Clean Architecture", Category = "Architecture", YearsOfExperience = 6, IsPrimary = true },
                new() { SkillName = "SQL Server", Category = "Database", YearsOfExperience = 9, IsPrimary = true },
                new() { SkillName = "MongoDB", Category = "Database", YearsOfExperience = 4, IsPrimary = false },
                new() { SkillName = "Redis", Category = "Database", YearsOfExperience = 4, IsPrimary = false },
                new() { SkillName = "Docker", Category = "DevOps", YearsOfExperience = 5, IsPrimary = false },
                new() { SkillName = "CI/CD", Category = "DevOps", YearsOfExperience = 5, IsPrimary = false }
            };

            foreach (var s in skills)
            {
                defaultProfile.Skills.Add(s);
            }

            await _context.ResumeProfiles.AddAsync(defaultProfile, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Database initialized and default seeds applied successfully.");
    }

    public async Task BackupDatabaseAsync(string targetPath, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Backing up database to {TargetPath}", targetPath);
        var dir = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var sourcePath = _context.Database.GetDbConnection().DataSource;
        if (File.Exists(sourcePath))
        {
            // Simple file copy for SQLite backup
            await Task.Run(() => File.Copy(sourcePath, targetPath, overwrite: true), cancellationToken);
            _logger.LogInformation("Database backup completed successfully.");
        }
        else
        {
            _logger.LogWarning("Source database file does not exist at {SourcePath}", sourcePath);
        }
    }
}

